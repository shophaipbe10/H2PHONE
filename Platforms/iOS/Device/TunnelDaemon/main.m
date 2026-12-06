#import <Foundation/Foundation.h>
#import <Security/Security.h>
#import <sys/kern_control.h>
#import <sys/socket.h>
#import <sys/sys_domain.h>
#import <sys/ioctl.h>
#import <net/if.h>
#import <unistd.h>
#import <errno.h>
#import <string.h>
#import "H2TunnelDaemonProtocol.h"

extern int proc_pidpath(int pid, void *buffer, uint32_t size);
static NSString * const H2TunnelServiceName = @"com.h2phone.tunnel-daemon";

typedef struct { uint32_t val[8]; } H2AuditToken;
@interface NSXPCConnection (H2AuditToken)
@property (nonatomic, readonly) H2AuditToken auditToken;
@end
typedef const struct __SecTask *H2SecTaskRef;
extern H2SecTaskRef SecTaskCreateWithAuditToken(CFAllocatorRef allocator, H2AuditToken token);
extern CFStringRef SecTaskCopySigningIdentifier(H2SecTaskRef task, CFErrorRef *error);

static BOOL H2Authorized(NSXPCConnection *connection) {
    H2SecTaskRef task = SecTaskCreateWithAuditToken(kCFAllocatorDefault, connection.auditToken);
    NSString *identifier = nil;
    if (task) {
        CFStringRef value = SecTaskCopySigningIdentifier(task, NULL);
        if (value) { identifier = [(__bridge NSString *)value copy]; CFRelease(value); }
        CFRelease(task);
    }
    if ([identifier isEqualToString:@"com.h2phone.app"] || [identifier isEqualToString:@"H2PHONE"]) return YES;
    char path[1024] = {0};
    if (proc_pidpath(connection.processIdentifier, path, sizeof(path)) <= 0) return NO;
    NSString *executable = @(path);
    return connection.effectiveUserIdentifier == 501 && [executable.lastPathComponent isEqualToString:@"H2PHONE"] &&
           [executable.stringByDeletingLastPathComponent.lastPathComponent isEqualToString:@"H2PHONE.app"];
}

static BOOL H2CreateUTUN(int *resultFD, NSString **resultName, NSString **errorMessage) {
    int fd = socket(PF_SYSTEM, SOCK_DGRAM, SYSPROTO_CONTROL);
    if (fd < 0) { if (errorMessage) *errorMessage = [NSString stringWithFormat:@"socket(PF_SYSTEM) lỗi errno %d: %s", errno, strerror(errno)]; return NO; }
    struct ctl_info info = {0};
    strlcpy(info.ctl_name, "com.apple.net.utun_control", sizeof(info.ctl_name));
    if (ioctl(fd, CTLIOCGINFO, &info) < 0) {
        if (errorMessage) *errorMessage = [NSString stringWithFormat:@"CTLIOCGINFO lỗi errno %d: %s", errno, strerror(errno)];
        close(fd); return NO;
    }
    struct sockaddr_ctl address = {0};
    address.sc_len = sizeof(address);
    address.sc_family = AF_SYSTEM;
    address.sc_sysaddr = AF_SYS_CONTROL;
    address.sc_id = info.ctl_id;
    address.sc_unit = 0;
    if (connect(fd, (struct sockaddr *)&address, sizeof(address)) < 0) {
        if (errorMessage) *errorMessage = [NSString stringWithFormat:@"connect utun lỗi errno %d: %s", errno, strerror(errno)];
        close(fd); return NO;
    }
    char interfaceName[IFNAMSIZ] = {0}; socklen_t nameLength = sizeof(interfaceName);
    if (getsockopt(fd, SYSPROTO_CONTROL, 2, interfaceName, &nameLength) < 0 || interfaceName[0] == '\0') {
        if (errorMessage) *errorMessage = [NSString stringWithFormat:@"đọc tên utun lỗi errno %d: %s", errno, strerror(errno)];
        close(fd); return NO;
    }
    if (resultFD) *resultFD = fd; else close(fd);
    if (resultName) *resultName = @(interfaceName);
    return YES;
}

@interface H2TunnelDaemon : NSObject <H2TunnelDaemonProtocol, NSXPCListenerDelegate>
@end

@implementation H2TunnelDaemon
- (BOOL)listener:(NSXPCListener *)listener shouldAcceptNewConnection:(NSXPCConnection *)connection {
    (void)listener;
    if (!H2Authorized(connection)) return NO;
    connection.exportedInterface = [NSXPCInterface interfaceWithProtocol:@protocol(H2TunnelDaemonProtocol)];
    connection.exportedObject = self;
    [connection resume];
    return YES;
}
- (void)diagnoseUTUNWithReply:(void (^)(BOOL, NSString *))reply {
    int fd = -1; NSString *name = nil; NSString *error = nil;
    BOOL success = H2CreateUTUN(&fd, &name, &error);
    if (fd >= 0) close(fd);
    reply(success, success ? [NSString stringWithFormat:@"Đã tạo và đóng %@ an toàn (uid=%d euid=%d). Chưa thay đổi route.", name, getuid(), geteuid()] : error);
}
- (void)stopTunnelWithReply:(void (^)(BOOL, NSString *))reply { reply(YES, @"Không có TUN đang chạy; bản chẩn đoán chưa thay đổi route."); }
- (void)tunnelStatusWithReply:(void (^)(BOOL, NSString *))reply { reply(NO, @"Sẵn sàng kiểm tra utun; chưa bật proxy toàn thiết bị."); }
@end

int main(int argc, char *argv[]) {
    @autoreleasepool {
        if (argc == 2 && strcmp(argv[1], "--diag-utun") == 0) {
            int fd = -1; NSString *name = nil; NSString *error = nil;
            BOOL success = H2CreateUTUN(&fd, &name, &error);
            if (fd >= 0) close(fd);
            fprintf(success ? stdout : stderr, "%s\n", (success ? [NSString stringWithFormat:@"utun ok: %@ uid=%d euid=%d", name, getuid(), geteuid()] : error).UTF8String);
            return success ? 0 : 1;
        }
        H2TunnelDaemon *daemon = [H2TunnelDaemon new];
        NSXPCListener *listener = [[NSXPCListener alloc] initWithMachServiceName:H2TunnelServiceName];
        listener.delegate = daemon;
        [listener resume];
        [[NSRunLoop currentRunLoop] run];
    }
    return 0;
}
