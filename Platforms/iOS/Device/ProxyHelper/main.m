#import <Foundation/Foundation.h>
#import "SystemConfigurationShim.h"
#import <sys/stat.h>
#import <unistd.h>
#import <errno.h>
#import <stdint.h>
#import <string.h>
#import <signal.h>
#import <arpa/inet.h>
#import <spawn.h>
#import <sys/wait.h>
#import "H2ProxyHelperProtocol.h"

extern int proc_pidpath(int pid, void *buffer, uint32_t size);

static NSString * const ServiceName = @"com.h2phone.proxy-helper";
static NSString * const AppIdentifier = @"com.h2phone.app";
// Fixed path so the helper needs no libroothide/libroot to resolve a jailbreak prefix.
static NSString *StatePath(void) { return @"/var/mobile/Library/Preferences/com.h2phone.proxy-state.plist"; }

typedef struct { uint32_t val[8]; } AuditToken;
@interface NSXPCConnection (AuditToken)
@property (nonatomic, readonly) AuditToken auditToken;
@end
typedef const struct __SecTask *SecTaskRef;
extern SecTaskRef SecTaskCreateWithAuditToken(CFAllocatorRef allocator, AuditToken token);
extern CFStringRef SecTaskCopySigningIdentifier(SecTaskRef task, CFErrorRef *error);

static NSMutableArray<NSString *> *TraceLines = nil;
static void TraceReset(void) { @synchronized (NSNull.null) { TraceLines = [NSMutableArray array]; } }
static void Trace(NSString *format, ...) NS_FORMAT_FUNCTION(1, 2);
static void Trace(NSString *format, ...) {
    va_list args; va_start(args, format);
    NSString *line = [[NSString alloc] initWithFormat:format arguments:args];
    va_end(args);
    @synchronized (NSNull.null) { if (!TraceLines) TraceLines = [NSMutableArray array]; [TraceLines addObject:[@"helper: " stringByAppendingString:line]]; }
}
static NSString *TraceText(void) { @synchronized (NSNull.null) { return [TraceLines componentsJoinedByString:@"\n"] ?: @""; } }

static NSString *ClientIdentifier(NSXPCConnection *connection) {
    SecTaskRef task = SecTaskCreateWithAuditToken(kCFAllocatorDefault, connection.auditToken);
    if (!task) return nil;
    CFStringRef identifier = SecTaskCopySigningIdentifier(task, NULL);
    NSString *result = identifier ? [(__bridge NSString *)identifier copy] : nil;
    if (identifier) CFRelease(identifier);
    CFRelease(task);
    return result;
}

static NSString *ClientExecutablePath(NSXPCConnection *connection) {
    char path[1024] = {0};
    return proc_pidpath(connection.processIdentifier, path, sizeof(path)) > 0 ? @(path) : nil;
}

static BOOL IsAuthorizedClient(NSXPCConnection *connection) {
    // Theos/ldid may expose either the bundle identifier or executable name as
    // the signing identifier, depending on the jailbreak signing pipeline.
    NSString *identifier = ClientIdentifier(connection);
    if ([identifier isEqualToString:AppIdentifier] || [identifier isEqualToString:@"H2PHONE"]) return YES;
    // RootHide đôi khi không trả signing identifier qua audit token. Chỉ fallback
    // cho app mobile có executable H2PHONE nằm trong bundle H2PHONE.app.
    NSString *path = ClientExecutablePath(connection);
    BOOL expectedPath = [path.lastPathComponent isEqualToString:@"H2PHONE"] &&
                        [path.stringByDeletingLastPathComponent.lastPathComponent isEqualToString:@"H2PHONE.app"];
    return connection.effectiveUserIdentifier == 501 && expectedPath;
}

static NSString *KeyNames(NSDictionary *dictionary) {
    return dictionary.count ? [[dictionary.allKeys sortedArrayUsingSelector:@selector(compare:)] componentsJoinedByString:@","] : @"(trống)";
}

static NSDictionary *Services(SCPreferencesRef preferences) {
    NSDictionary *value = (__bridge NSDictionary *)SCPreferencesGetValue(preferences, kSCPrefNetworkServices);
    return [value isKindOfClass:NSDictionary.class] ? value : nil;
}

static NSDictionary *Entity(NSDictionary *services, NSString *serviceID, CFStringRef entity) {
    NSDictionary *service = [services[serviceID] isKindOfClass:NSDictionary.class] ? services[serviceID] : nil;
    NSDictionary *value = service[(__bridge NSString *)entity];
    return [value isKindOfClass:NSDictionary.class] ? value : nil;
}

// iOS lưu Wi‑Fi với Type=Ethernet, Hardware=AirPort, DeviceName=en0; macOS dùng Type=IEEE80211.
static BOOL IsWiFiService(NSDictionary *services, NSString *serviceID) {
    NSDictionary *interface = Entity(services, serviceID, kSCEntNetInterface);
    if ([interface[@"Type"] isEqualToString:@"IEEE80211"]) return YES;
    if ([interface[@"Hardware"] isEqualToString:@"AirPort"]) return YES;
    if ([interface[@"DeviceName"] isEqualToString:@"en0"]) return YES;
    NSString *name = [interface[@"UserDefinedName"] isKindOfClass:NSString.class] ? interface[@"UserDefinedName"] : nil;
    NSString *serviceName = [services[serviceID][@"UserDefinedName"] isKindOfClass:NSString.class] ? services[serviceID][@"UserDefinedName"] : nil;
    for (NSString *candidate in @[name ?: @"", serviceName ?: @""]) {
        if ([candidate rangeOfString:@"Wi-Fi" options:NSCaseInsensitiveSearch].location != NSNotFound ||
            [candidate rangeOfString:@"WLAN" options:NSCaseInsensitiveSearch].location != NSNotFound) return YES;
    }
    return NO;
}

static NSString *WiFiServiceID(SCPreferencesRef preferences, NSDictionary *services) {
    CFPropertyListRef currentSet = SCPreferencesGetValue(preferences, kSCPrefCurrentSet);
    if (currentSet && CFGetTypeID(currentSet) == CFStringGetTypeID()) {
        NSDictionary *set = (__bridge NSDictionary *)SCPreferencesPathGetValue(preferences, (CFStringRef)currentSet);
        NSDictionary *network = [set[@"Network"] isKindOfClass:NSDictionary.class] ? set[@"Network"] : nil;
        NSDictionary *setServices = [network[(__bridge NSString *)kSCCompService] isKindOfClass:NSDictionary.class]
            ? network[(__bridge NSString *)kSCCompService] : nil;
        for (NSString *serviceID in setServices) {
            if (IsWiFiService(services, serviceID)) return serviceID;
        }
    }
    // Không đọc được bộ cấu hình hiện tại: tìm trực tiếp trong toàn bộ dịch vụ mạng.
    for (NSString *serviceID in services) {
        if ([services[serviceID] isKindOfClass:NSDictionary.class] && IsWiFiService(services, serviceID)) return serviceID;
    }
    return nil;
}

static NSDictionary *ReadState(void) {
    NSDictionary *state = [NSDictionary dictionaryWithContentsOfFile:StatePath()];
    return [state isKindOfClass:NSDictionary.class] ? state : nil;
}

static NSArray<NSString *> *AuthKeys(void) {
    NSMutableArray *keys = [NSMutableArray array];
    for (NSString *prefix in @[@"HTTP", @"HTTPS", @"SOCKS"]) {
        for (NSString *suffix in @[@"ProxyAuthenticated", @"ProxyUsername", @"ProxyPassword", @"User", @"Password"]) [keys addObject:[prefix stringByAppendingString:suffix]];
    }
    return keys;
}

// Bỏ mật khẩu khỏi file trạng thái vì lý do bảo mật (không lưu plaintext vào disk).
static NSDictionary *WithoutSecrets(NSDictionary *proxies) {
    if (![proxies isKindOfClass:NSDictionary.class]) return proxies;
    NSMutableDictionary *copy = [proxies mutableCopy];
    for (NSString *prefix in @[@"HTTP", @"HTTPS", @"SOCKS"]) {
        [copy removeObjectForKey:[prefix stringByAppendingString:@"ProxyPassword"]];
        [copy removeObjectForKey:[prefix stringByAppendingString:@"Password"]];
    }
    return copy;
}

static BOOL SameProxies(NSDictionary *a, NSDictionary *b) {
    return [WithoutSecrets(a) isEqualToDictionary:WithoutSecrets(b)];
}

// Trả về host chuẩn hóa (IPv6 bỏ ngoặc vuông) hoặc nil nếu không hợp lệ.
static NSString *NormalizedHost(NSString *host) {
    if (![host isKindOfClass:NSString.class] || host.length == 0 || host.length > 253) return nil;
    if ([host hasPrefix:@"["] && [host hasSuffix:@"]"]) {
        host = [host substringWithRange:NSMakeRange(1, host.length - 2)];
        if (![host containsString:@":"]) return nil;
    }
    if ([host containsString:@":"]) {
        struct in6_addr address;
        return inet_pton(AF_INET6, host.UTF8String, &address) == 1 ? host : nil;
    }
    for (NSString *label in [host componentsSeparatedByString:@"."]) {
        if (label.length == 0 || label.length > 63 || [label hasPrefix:@"-"] || [label hasSuffix:@"-"]) return nil;
        for (NSUInteger i = 0; i < label.length; i++) {
            unichar c = [label characterAtIndex:i];
            if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || c == '-')) return nil;
        }
    }
    return host;
}

static BOOL StateExists(void) { return [NSFileManager.defaultManager fileExistsAtPath:StatePath()]; }

static BOOL WriteState(NSDictionary *state, NSString **message) {
    NSString *directory = StatePath().stringByDeletingLastPathComponent;
    if (![NSFileManager.defaultManager createDirectoryAtPath:directory withIntermediateDirectories:YES attributes:@{NSFilePosixPermissions:@0700} error:nil]) {
        if (message) *message = @"Không tạo được vùng lưu trạng thái proxy."; return NO;
    }
    NSData *data = [NSPropertyListSerialization dataWithPropertyList:state format:NSPropertyListBinaryFormat_v1_0 options:0 error:nil];
    if (!data || ![data writeToFile:StatePath() options:NSDataWritingAtomic error:nil]) {
        if (message) *message = @"Không lưu được trạng thái để khôi phục proxy."; return NO;
    }
    chmod(StatePath().fileSystemRepresentation, 0600);
    return YES;
}

static BOOL SetServices(SCPreferencesRef preferences, NSDictionary *services, NSString **message) {
    BOOL set = SCPreferencesSetValue(preferences, kSCPrefNetworkServices, (__bridge CFDictionaryRef)services);
    Trace(@"SCPreferencesSetValue: %@", set ? @"ok" : @"lỗi");
    BOOL committed = set && SCPreferencesCommitChanges(preferences);
    if (set) Trace(@"SCPreferencesCommitChanges: %@", committed ? @"ok" : @"lỗi");
    if (!set || !committed) {
        if (message) *message = @"SystemConfiguration không thể lưu cấu hình Wi‑Fi."; return NO;
    }
    BOOL applyOK = SCPreferencesApplyChanges(preferences);
    Trace(@"SCPreferencesApplyChanges: %@", applyOK ? @"ok" : @"lỗi");
    if (!applyOK) {
        if (message) *message = @"iOS không xác nhận áp dụng cấu hình Wi‑Fi."; return NO;
    }
    return YES;
}

static BOOL Restore(SCPreferencesRef preferences, NSDictionary *state, NSString **message) {
    NSString *serviceID = state[@"serviceID"];
    NSDictionary *applied = state[@"applied"];
    NSDictionary *services = Services(preferences);
    NSDictionary *current = Entity(services, serviceID, kSCEntNetProxies);
    NSDictionary *original = state[@"original"];
    BOOL hadOriginal = [state[@"hadOriginal"] boolValue];
    if (![serviceID isKindOfClass:NSString.class] || ![applied isKindOfClass:NSDictionary.class] || !services) {
        if (message) *message = @"Trạng thái proxy không hợp lệ; không khôi phục để tránh ghi đè."; return NO;
    }
    BOOL alreadyOriginal = hadOriginal ? SameProxies(current, original) : current == nil;
    if (alreadyOriginal) { [NSFileManager.defaultManager removeItemAtPath:StatePath() error:nil]; return YES; }
    if (!SameProxies(current, applied)) {
        if (message) *message = @"Proxy Wi‑Fi đã được đổi bên ngoài H2PHONE; không ghi đè cấu hình mới."; return NO;
    }
    NSMutableDictionary *updatedServices = [services mutableCopy];
    NSMutableDictionary *service = [updatedServices[serviceID] mutableCopy];
    if (!service) { if (message) *message = @"Không tìm thấy dịch vụ Wi‑Fi cần khôi phục."; return NO; }
    if (hadOriginal) service[(__bridge NSString *)kSCEntNetProxies] = original;
    else [service removeObjectForKey:(__bridge NSString *)kSCEntNetProxies];
    updatedServices[serviceID] = service;
    if (!SetServices(preferences, updatedServices, message)) return NO;
    [NSFileManager.defaultManager removeItemAtPath:StatePath() error:nil];
    return YES;
}

@interface ProxyHelper : NSObject <H2ProxyHelperProtocol, NSXPCListenerDelegate>
@property (nonatomic, strong) NSXPCListener *listener;
@end

static NSString *LastRejection = nil;

// Gói reply để message kèm vết chẩn đoán của helper (sau HelperLogMarker).
static void (^TracedReply(void (^reply)(BOOL, NSString *)))(BOOL, NSString *) {
    return ^(BOOL ok, NSString *message) {
        reply(ok, [(message ?: @"") stringByAppendingFormat:@"%@%@", HelperLogMarker, TraceText()]);
    };
}

@implementation ProxyHelper
- (BOOL)listener:(NSXPCListener *)listener shouldAcceptNewConnection:(NSXPCConnection *)connection {
    if (!IsAuthorizedClient(connection)) {
        LastRejection = [NSString stringWithFormat:@"đã từ chối XPC id='%@', path='%@' (pid %d, uid %u)", ClientIdentifier(connection) ?: @"?", ClientExecutablePath(connection) ?: @"?", connection.processIdentifier, connection.effectiveUserIdentifier];
        fprintf(stderr, "%s\n", LastRejection.UTF8String);
        return NO;
    }
    fprintf(stderr, "đã chấp nhận XPC id='%s', path='%s' (pid %d, uid %u)\n", (ClientIdentifier(connection) ?: @"?").UTF8String, (ClientExecutablePath(connection) ?: @"?").UTF8String, connection.processIdentifier, connection.effectiveUserIdentifier);
    connection.exportedInterface = [NSXPCInterface interfaceWithProtocol:@protocol(H2ProxyHelperProtocol)];
    connection.exportedObject = self;
    [connection resume];
    return YES;
}

- (void)applyProxyType:(NSString *)type host:(NSString *)host port:(NSNumber *)port username:(NSString *)username password:(NSString *)password reply:(void (^)(BOOL, NSString *))reply {
    TraceReset();
    if (LastRejection) { Trace(@"%@", LastRejection); LastRejection = nil; }
    reply = TracedReply(reply);
    Trace(@"uid=%d euid=%d pid=%d, nhận yêu cầu áp dụng %@ (xác thực: %@)", getuid(), geteuid(), getpid(), type, (username.length && password.length) ? @"có" : @"không");
    if (![type isEqualToString:@"http"] && ![type isEqualToString:@"socks5"]) { reply(NO, @"Loại proxy không được hỗ trợ."); return; }
    if (![username isKindOfClass:NSString.class]) username = @"";
    if (![password isKindOfClass:NSString.class]) password = @"";
    if (username.length > 256 || password.length > 1024) { reply(NO, @"Tên đăng nhập hoặc mật khẩu proxy quá dài."); return; }
    if (!NormalizedHost(host)) { reply(NO, @"Host proxy không hợp lệ."); return; }
    host = NormalizedHost(host);
    if ((username.length > 0) != (password.length > 0)) {
        reply(NO, @"Cần nhập đủ cả tên đăng nhập và mật khẩu, hoặc để trống cả hai."); return;
    }
    if (![port isKindOfClass:NSNumber.class] || port.integerValue < 1 || port.integerValue > 65535) { reply(NO, @"Port proxy phải từ 1 đến 65535."); return; }

    SCPreferencesRef preferences = SCPreferencesCreate(NULL, CFSTR("com.h2phone.proxy-helper"), NULL);
    if (!preferences) { reply(NO, @"Không mở được SystemConfiguration."); return; }
    if (!SCPreferencesLock(preferences, FALSE)) { CFRelease(preferences); reply(NO, @"Cấu hình mạng đang bận; hãy thử lại."); return; }
    NSDictionary *services = Services(preferences);
    Trace(@"SCPreferencesLock ok, %lu dịch vụ mạng", (unsigned long)services.count);
    NSString *serviceID = WiFiServiceID(preferences, services);
    if (!serviceID) {
        NSMutableArray *summary = [NSMutableArray array];
        for (NSString *candidate in services) {
            NSDictionary *interface = Entity(services, candidate, kSCEntNetInterface);
            [summary addObject:[NSString stringWithFormat:@"%@/%@/%@", interface[@"Type"] ?: @"?", interface[@"Hardware"] ?: @"?", interface[@"DeviceName"] ?: @"?"]];
        }
        SCPreferencesUnlock(preferences); CFRelease(preferences);
        reply(NO, [NSString stringWithFormat:@"Không tìm thấy dịch vụ Wi‑Fi hiện tại (%lu dịch vụ: %@).", (unsigned long)services.count, [summary componentsJoinedByString:@", "]]);
        return;
    }

    NSDictionary *state = ReadState();
    if (!state && StateExists()) { SCPreferencesUnlock(preferences); CFRelease(preferences); reply(NO, @"File trạng thái proxy bị lỗi; không thay đổi Wi‑Fi."); return; }
    if (state && ![state[@"serviceID"] isEqualToString:serviceID]) {
        NSString *restoreMessage = nil;
        if (!Restore(preferences, state, &restoreMessage)) { SCPreferencesUnlock(preferences); CFRelease(preferences); reply(NO, restoreMessage); return; }
        state = nil; services = Services(preferences);
    }
    NSDictionary *current = Entity(services, serviceID, kSCEntNetProxies);
    Trace(@"service Wi‑Fi %@, khóa proxy hiện có: %@, state: %@", serviceID, KeyNames(current), state ? @"có" : @"không");
    NSDictionary *original = state ? state[@"original"] : current;
    BOOL hadOriginal = state ? [state[@"hadOriginal"] boolValue] : current != nil;
    if (state && !SameProxies(current, state[@"applied"])) {
        SCPreferencesUnlock(preferences); CFRelease(preferences); reply(NO, @"Proxy Wi‑Fi đã đổi bên ngoài H2PHONE; hãy khôi phục thủ công trước."); return;
    }

    NSMutableDictionary *applied = current ? [current mutableCopy] : [NSMutableDictionary dictionary];
    [applied removeObjectsForKeys:@[@"HTTPEnable",@"HTTPProxy",@"HTTPPort",@"HTTPSEnable",@"HTTPSProxy",@"HTTPSPort",@"SOCKSEnable",@"SOCKSProxy",@"SOCKSPort"]];
    [applied removeObjectsForKeys:AuthKeys()];
    BOOL authenticated = username.length && password.length;
    if ([type isEqualToString:@"http"]) {
        applied[@"HTTPEnable"]=@1; applied[@"HTTPProxy"]=host; applied[@"HTTPPort"]=port;
        applied[@"HTTPSEnable"]=@1; applied[@"HTTPSProxy"]=host; applied[@"HTTPSPort"]=port;
        if (authenticated) {
            for (NSString *prefix in @[@"HTTP", @"HTTPS"]) {
                applied[[prefix stringByAppendingString:@"ProxyAuthenticated"]]=@1;
                applied[[prefix stringByAppendingString:@"ProxyUsername"]]=username;
                applied[[prefix stringByAppendingString:@"ProxyPassword"]]=password;
                applied[[prefix stringByAppendingString:@"User"]]=username;
                applied[[prefix stringByAppendingString:@"Password"]]=password;
            }
        }
    } else {
        applied[@"SOCKSEnable"]=@1; applied[@"SOCKSProxy"]=host; applied[@"SOCKSPort"]=port;
        if (authenticated) {
            applied[@"SOCKSProxyAuthenticated"]=@1;
            applied[@"SOCKSProxyUsername"]=username;
            applied[@"SOCKSProxyPassword"]=password;
            applied[@"SOCKSUser"]=username;
            applied[@"SOCKSPassword"]=password;
        }
    }
    NSMutableDictionary *updatedServices = [services mutableCopy];
    NSMutableDictionary *service = [updatedServices[serviceID] mutableCopy];
    service[(__bridge NSString *)kSCEntNetProxies] = applied;
    Trace(@"khóa proxy sẽ ghi: %@", KeyNames(applied));
    updatedServices[serviceID] = service;
    NSString *message = nil;
    BOOL success = SetServices(preferences, updatedServices, &message);
    NSDictionary *newState = @{ @"serviceID":serviceID, @"hadOriginal":@(hadOriginal), @"original":WithoutSecrets(original) ?: @{}, @"applied":WithoutSecrets(applied) };
    if (success && !WriteState(newState, &message)) {
        NSMutableDictionary *rollback = [updatedServices mutableCopy];
        NSMutableDictionary *rollbackService = [rollback[serviceID] mutableCopy];
        if (hadOriginal) rollbackService[(__bridge NSString *)kSCEntNetProxies] = original;
        else [rollbackService removeObjectForKey:(__bridge NSString *)kSCEntNetProxies];
        rollback[serviceID] = rollbackService;
        SetServices(preferences, rollback, NULL);
        success = NO;
    }
    SCPreferencesUnlock(preferences); CFRelease(preferences);
    reply(success, success ? @"Đã áp dụng proxy cho Wi‑Fi hiện tại." : message);
}

- (void)restoreProxyWithReply:(void (^)(BOOL, NSString *))reply {
    TraceReset();
    reply = TracedReply(reply);
    Trace(@"uid=%d euid=%d pid=%d, nhận yêu cầu khôi phục", getuid(), geteuid(), getpid());
    NSDictionary *state = ReadState();
    if (!state) { reply(!StateExists(), StateExists() ? @"File trạng thái proxy bị lỗi; không thể khôi phục an toàn." : @"Không có cấu hình proxy Wi‑Fi cần khôi phục."); return; }
    SCPreferencesRef preferences = SCPreferencesCreate(NULL, CFSTR("com.h2phone.proxy-helper"), NULL);
    if (!preferences || !SCPreferencesLock(preferences, FALSE)) { if (preferences) CFRelease(preferences); reply(NO, @"Cấu hình mạng đang bận; hãy thử lại."); return; }
    NSString *message = nil;
    BOOL success = Restore(preferences, state, &message);
    SCPreferencesUnlock(preferences); CFRelease(preferences);
    reply(success, success ? @"Đã khôi phục cấu hình Wi‑Fi trước đó." : message);
}
@end

static NSString *RunTool(NSString *path, NSArray<NSString *> *arguments) {
    if (access(path.fileSystemRepresentation, X_OK) != 0) return nil;
    int fds[2];
    if (pipe(fds) != 0) return nil;
    posix_spawn_file_actions_t actions;
    posix_spawn_file_actions_init(&actions);
    posix_spawn_file_actions_adddup2(&actions, fds[1], STDOUT_FILENO);
    posix_spawn_file_actions_adddup2(&actions, fds[1], STDERR_FILENO);
    posix_spawn_file_actions_addclose(&actions, fds[0]);
    NSMutableArray<NSString *> *argv = [NSMutableArray arrayWithObject:path];
    [argv addObjectsFromArray:arguments];
    char **cArgv = calloc(argv.count + 1, sizeof(char *));
    for (NSUInteger i = 0; i < argv.count; i++) cArgv[i] = (char *)argv[i].fileSystemRepresentation;
    char *env[] = { "PATH=/usr/bin:/bin:/usr/sbin:/sbin", NULL };
    pid_t pid = 0;
    int result = posix_spawn(&pid, path.fileSystemRepresentation, &actions, NULL, cArgv, env);
    free(cArgv);
    posix_spawn_file_actions_destroy(&actions);
    close(fds[1]);
    if (result != 0) { close(fds[0]); return [NSString stringWithFormat:@"spawn %@ lỗi %d", path, result]; }
    NSMutableData *output = [NSMutableData data];
    char buffer[512]; ssize_t count;
    while ((count = read(fds[0], buffer, sizeof(buffer))) > 0 && output.length < 65536) [output appendBytes:buffer length:(NSUInteger)count];
    close(fds[0]);
    int status = 0;
    waitpid(pid, &status, 0);
    return [[NSString alloc] initWithData:output encoding:NSUTF8StringEncoding] ?: @"";
}

// Báo trạng thái cài đặt và trạng thái job trong launchd để biết vì sao XPC không trả lời.
static NSString *Diagnostics(void) {
    NSMutableArray<NSString *> *lines = [NSMutableArray array];
    char selfPath[1024] = {0};
    proc_pidpath(getpid(), selfPath, sizeof(selfPath));
    [lines addObject:[NSString stringWithFormat:@"diag: helper chạy từ %s (uid=%d euid=%d)", selfPath, getuid(), geteuid()]];
    NSString *self = @(selfPath);
    NSString *suffix = @"/usr/libexec/H2ProxyHelper";
    NSString *rootHidePrefix = [self hasSuffix:suffix] ? [self substringToIndex:self.length - suffix.length] : nil;
    if (!rootHidePrefix.length) {
        NSString *bundles = @"/private/var/containers/Bundle/Application";
        NSError *listError = nil;
        for (NSString *name in [NSFileManager.defaultManager contentsOfDirectoryAtPath:bundles error:&listError] ?: @[]) {
            if ([name hasPrefix:@".jbroot-"]) rootHidePrefix = [bundles stringByAppendingPathComponent:name];
        }
        if (!rootHidePrefix.length) [lines addObject:[NSString stringWithFormat:@"diag: không dò được .jbroot-* (%@)", listError.localizedDescription ?: @"không có thư mục"]];
    }
    NSMutableArray<NSString *> *paths = [NSMutableArray arrayWithArray:@[@"/basebin/H2ProxyHelper", @"/basebin/LaunchDaemons/com.h2phone.proxy-helper.plist", @"/var/jb/usr/libexec/H2ProxyHelper", @"/var/jb/Library/LaunchDaemons/com.h2phone.proxy-helper.plist"]];
    if (rootHidePrefix.length) {
        [lines addObject:[@"diag: prefix RootHide suy ra " stringByAppendingString:rootHidePrefix]];
        [paths addObject:[rootHidePrefix stringByAppendingString:@"/basebin/H2ProxyHelper"]];
        [paths addObject:[rootHidePrefix stringByAppendingString:@"/basebin/LaunchDaemons/com.h2phone.proxy-helper.plist"]];
    }
    for (NSString *path in paths) {
        struct stat info;
        if (stat(path.fileSystemRepresentation, &info) == 0) [lines addObject:[NSString stringWithFormat:@"diag: %@ có (mode %o, uid %d)", path, info.st_mode & 07777, info.st_uid]];
        else [lines addObject:[NSString stringWithFormat:@"diag: %@ không có (errno %d)", path, errno]];
    }
    NSMutableArray<NSString *> *logPaths = [NSMutableArray arrayWithArray:@[@"/var/tmp/h2phone-postinst.log", @"/var/tmp/h2proxyhelper.log"]];
    if (rootHidePrefix.length) {
        [logPaths addObject:[rootHidePrefix stringByAppendingString:@"/var/tmp/h2phone-postinst.log"]];
        [logPaths addObject:[rootHidePrefix stringByAppendingString:@"/var/tmp/h2proxyhelper.log"]];
    }
    for (NSString *logPath in logPaths) {
        NSString *content = [NSString stringWithContentsOfFile:logPath encoding:NSUTF8StringEncoding error:nil];
        if (content.length) [lines addObject:[NSString stringWithFormat:@"diag: %@:\n%@", logPath, (content.length > 1200 ? [content substringFromIndex:content.length - 1200] : content)]];
        else [lines addObject:[NSString stringWithFormat:@"diag: %@ trống hoặc không đọc được", logPath]];
    }
    NSString *launchctl = nil;
    NSMutableArray<NSString *> *launchctlPaths = [NSMutableArray arrayWithArray:@[@"/bin/launchctl", @"/usr/bin/launchctl", @"/var/jb/usr/bin/launchctl", @"/basebin/launchctl"]];
    if (rootHidePrefix.length) {
        [launchctlPaths addObject:[rootHidePrefix stringByAppendingString:@"/basebin/launchctl"]];
        [launchctlPaths addObject:[rootHidePrefix stringByAppendingString:@"/usr/bin/launchctl"]];
    }
    NSString *launchctlTool = nil;
    for (NSString *domain in @[@"system/", @"user/501/"]) {
        launchctl = nil;
        for (NSString *tool in (launchctlTool ? @[launchctlTool] : launchctlPaths)) {
            launchctl = RunTool(tool, @[@"print", [domain stringByAppendingString:ServiceName]]);
            if (launchctl) { launchctlTool = tool; break; }
            [lines addObject:[NSString stringWithFormat:@"diag: %@ không chạy được (errno %d)", tool, errno]];
        }
        if (!launchctl) {
            [lines addObject:@"diag: không chạy được launchctl (có thể do sandbox của app)"];
            return [lines componentsJoinedByString:@"\n"];
        }
        NSArray *keys = @[@"state =", @"pid =", @"runs =", @"last exit", @"program =", @"path =", @"active count", @"immediate reason", @"exit reason", @"Could not find", @"not found"];
        NSUInteger matched = 0;
        for (NSString *line in [launchctl componentsSeparatedByString:@"\n"]) {
            NSString *trimmed = [line stringByTrimmingCharactersInSet:NSCharacterSet.whitespaceCharacterSet];
            for (NSString *key in keys) {
                if ([trimmed rangeOfString:key].location != NSNotFound) { [lines addObject:[NSString stringWithFormat:@"diag: launchctl %@ %@", domain, trimmed]]; matched++; break; }
            }
        }
        if (!matched) [lines addObject:[NSString stringWithFormat:@"diag: launchctl %@ %@", domain, (launchctl.length > 300 ? [launchctl substringToIndex:300] : launchctl)]];
    }
    return [lines componentsJoinedByString:@"\n"];
}

// Chế độ dòng lệnh cho helper setuid-root: app gọi trực tiếp, không cần launchd/XPC.
// Mã thoát 3 nghĩa là helper chưa có quyền root để app chuyển sang XPC.
static int RunCommandLine(int argc, char *argv[]) {
    if (geteuid() != 0) { puts("Helper proxy chưa có quyền root."); return 3; }
    char parentPath[1024] = {0};
    int parentPathLength = proc_pidpath(getppid(), parentPath, sizeof(parentPath));
    // Một số môi trường RootHide không cho đọc đường dẫn tiến trình cha; khi đó chỉ chấp nhận user mobile.
    if (parentPathLength <= 0) {
        if (getuid() != 501) { printf("Không đọc được tiến trình cha (errno %d).\n", errno); return 4; }
    } else if (!strstr(parentPath, "H2PHONE")) {
        printf("Chỉ H2PHONE được phép gọi helper proxy (cha: %s).\n", parentPath); return 4;
    }
    if (argc == 2 && strcmp(argv[1], "--cli-diag") == 0) { puts(Diagnostics().UTF8String); return 0; }
    setgid(0); setuid(0);
    ProxyHelper *helper = [ProxyHelper new];
    __block BOOL success = NO;
    __block NSString *text = nil;
    void (^reply)(BOOL, NSString *) = ^(BOOL ok, NSString *message) { success = ok; text = message; };
    @try {
        if (argc == 2 && strcmp(argv[1], "--cli-restore") == 0) {
            [helper restoreProxyWithReply:reply];
        } else if ((argc == 5 || argc == 6) && strcmp(argv[1], "--cli-apply") == 0) {
            // Thông tin đăng nhập đọc từ stdin để không lộ trong danh sách tiến trình.
            NSString *username = @"", *password = @"";
            if (argc == 6 && strcmp(argv[5], "--auth-stdin") == 0) {
                char userLine[512] = {0}, passLine[2048] = {0};
                if (fgets(userLine, sizeof(userLine), stdin)) userLine[strcspn(userLine, "\n")] = 0;
                if (fgets(passLine, sizeof(passLine), stdin)) passLine[strcspn(passLine, "\n")] = 0;
                username = @(userLine); password = @(passLine);
            }
            [helper applyProxyType:@(argv[2]) host:@(argv[3]) port:@(atoi(argv[4])) username:username password:password reply:reply];
        } else {
            return 2;
        }
    } @catch (NSException *exception) {
        printf("Helper gặp ngoại lệ %s: %s\n", exception.name.UTF8String, exception.reason.UTF8String);
        return 5;
    }
    puts((text ?: @"").UTF8String);
    return success ? 0 : 1;
}

static int RestoreBeforeRemoval(void) {
    NSDictionary *state = ReadState();
    if (!state) return StateExists() ? 1 : 0;
    SCPreferencesRef preferences = SCPreferencesCreate(NULL, CFSTR("com.h2phone.proxy-helper.remove"), NULL);
    if (!preferences || !SCPreferencesLock(preferences, FALSE)) { if (preferences) CFRelease(preferences); return 1; }
    BOOL success = Restore(preferences, state, NULL);
    SCPreferencesUnlock(preferences); CFRelease(preferences);
    return success ? 0 : 1;
}

static void CrashSignalHandler(int sig) {
    static const char message[] = "daemon crash: fatal signal\n";
    write(STDERR_FILENO, message, sizeof(message) - 1);
    signal(sig, SIG_DFL);
    raise(sig);
}

static void UncaughtExceptionHandler(NSException *exception) {
    fprintf(stderr, "daemon exception %s: %s\n", exception.name.UTF8String, exception.reason.UTF8String);
    fflush(stderr);
}

int main(int argc, char *argv[]) {
    @autoreleasepool {
        NSSetUncaughtExceptionHandler(UncaughtExceptionHandler);
        const int crashSignals[] = {SIGSEGV, SIGABRT, SIGBUS, SIGILL, SIGTRAP};
        for (size_t i = 0; i < sizeof(crashSignals) / sizeof(crashSignals[0]); i++) signal(crashSignals[i], CrashSignalHandler);
        if (argc == 2 && strcmp(argv[1], "--restore") == 0) return RestoreBeforeRemoval();
        if (argc >= 2 && strncmp(argv[1], "--cli-", 6) == 0) return RunCommandLine(argc, argv);
        fprintf(stderr, "daemon khởi động pid=%d uid=%d euid=%d\n", getpid(), getuid(), geteuid()); fflush(stderr);
        ProxyHelper *helper = [ProxyHelper new];
        helper.listener = [[NSXPCListener alloc] initWithMachServiceName:ServiceName];
        helper.listener.delegate = helper;
        [helper.listener resume];
        fprintf(stderr, "daemon đã resume listener %s\n", ServiceName.UTF8String); fflush(stderr);
        [NSRunLoop.currentRunLoop run];
    }
    return 0;
}
