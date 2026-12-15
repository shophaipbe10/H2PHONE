#import <Foundation/Foundation.h>
#import <Security/Security.h>
#import <sys/socket.h>
#import <sys/ioctl.h>
#import <net/if.h>
#import <unistd.h>
#import <errno.h>
#import <string.h>
#import <spawn.h>
#import <sys/wait.h>
#import <arpa/inet.h>
#import <netdb.h>
#import <stdatomic.h>
#import <sys/stat.h>
#import "H2TunnelDaemonProtocol.h"
#import "KernelControlShim.h"
#import "H2SystemConfigurationShim.h"
#import "tun2proxy.h"

extern int proc_pidpath(int pid, void *buffer, uint32_t size);
static NSString * const H2TunnelServiceName = @"com.h2phone.tunnel-daemon";
static int H2TunnelFD = -1;
static NSString *H2TunnelInterface = nil;
static NSString *H2ProxyAddress = nil;
static NSString *H2ProxyGateway = nil;
static NSString *H2ProxyInterface = nil;
static NSString *H2RouteExecutable = nil;
static NSString *H2IfconfigExecutable = nil;
static BOOL H2EngineRunning = NO;
static BOOL H2FailedClosed = NO;
static BOOL H2StopRequested = NO;
static NSString *H2LastStatusMessage = nil;
static atomic_bool H2EngineExited;
static atomic_int H2EngineExitCode;
static dispatch_queue_t H2TunnelQueue;
extern char **environ;

static NSString *H2DNSStatePath(void) {
    return @"/var/mobile/Library/Preferences/com.h2phone.tunnel-dns.plist";
}

static void H2Trace(NSMutableArray<NSString *> *trace, BOOL pass, NSString *format, ...) NS_FORMAT_FUNCTION(3, 4);
static void H2Trace(NSMutableArray<NSString *> *trace, BOOL pass, NSString *format, ...) {
    va_list args; va_start(args, format);
    NSString *message = [[NSString alloc] initWithFormat:format arguments:args];
    va_end(args);
    [trace addObject:[NSString stringWithFormat:@"[%@] %@", pass ? @"PASS" : @"FAIL", message]];
}
static NSString *H2TraceReply(NSArray<NSString *> *trace, NSString *message) {
    (void)trace;
    return message ?: @"";
}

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
    struct h2_ctl_info info = {0};
    strlcpy(info.ctl_name, "com.apple.net.utun_control", sizeof(info.ctl_name));
    if (ioctl(fd, CTLIOCGINFO, &info) < 0) {
        if (errorMessage) *errorMessage = [NSString stringWithFormat:@"CTLIOCGINFO lỗi errno %d: %s", errno, strerror(errno)];
        close(fd); return NO;
    }
    struct h2_sockaddr_ctl address = {0};
    address.sc_len = sizeof(address);
    address.sc_family = AF_SYSTEM;
    address.ss_sysaddr = AF_SYS_CONTROL;
    address.sc_id = info.ctl_id;
    address.sc_unit = 0;
    if (connect(fd, (struct sockaddr *)&address, sizeof(address)) < 0) {
        if (errorMessage) *errorMessage = [NSString stringWithFormat:@"connect utun lỗi errno %d: %s", errno, strerror(errno)];
        close(fd); return NO;
    }
    char interfaceName[IFNAMSIZ] = {0}; socklen_t nameLength = sizeof(interfaceName);
    if (getsockopt(fd, SYSPROTO_CONTROL, H2_UTUN_OPT_IFNAME, interfaceName, &nameLength) < 0 || interfaceName[0] == '\0') {
        if (errorMessage) *errorMessage = [NSString stringWithFormat:@"đọc tên utun lỗi errno %d: %s", errno, strerror(errno)];
        close(fd); return NO;
    }
    if (resultFD) *resultFD = fd; else close(fd);
    if (resultName) *resultName = @(interfaceName);
    return YES;
}

static BOOL H2Run(NSArray<NSString *> *arguments, NSString **errorMessage) {
    if (!arguments.count) return NO;
    char **argv = calloc(arguments.count + 1, sizeof(char *));
    for (NSUInteger index = 0; index < arguments.count; index++) {
        argv[index] = strdup(arguments[index].UTF8String);
    }
    pid_t pid = 0; int status = 0;
    int result = posix_spawn(&pid, argv[0], NULL, NULL, argv, environ);
    for (NSUInteger index = 0; index < arguments.count; index++) free(argv[index]);
    free(argv);
    if (result == 0 && waitpid(pid, &status, 0) >= 0 && WIFEXITED(status) && WEXITSTATUS(status) == 0) return YES;
    if (errorMessage) *errorMessage = [NSString stringWithFormat:@"Lệnh %@ thất bại (%d/%d).", arguments.firstObject, result, status];
    return NO;
}

static BOOL H2RunTraced(NSArray<NSString *> *arguments, NSMutableArray<NSString *> *trace, NSString **errorMessage) {
    BOOL success = H2Run(arguments, errorMessage);
    NSString *failure = errorMessage ? *errorMessage : nil;
    H2Trace(trace, success, @"lệnh: %@%@", [arguments componentsJoinedByString:@" "], success ? @"" : [NSString stringWithFormat:@" — %@", failure ?: @"lỗi không rõ"]);
    return success;
}

static BOOL H2RunCapture(NSArray<NSString *> *arguments, NSString **outputMessage, int *exitCode, NSString **errorMessage) {
    if (!arguments.count) return NO;
    int fds[2] = {-1, -1};
    if (pipe(fds) != 0) {
        if (errorMessage) *errorMessage = [NSString stringWithFormat:@"pipe lỗi errno %d: %s", errno, strerror(errno)];
        return NO;
    }
    char **argv = calloc(arguments.count + 1, sizeof(char *));
    for (NSUInteger index = 0; index < arguments.count; index++) argv[index] = strdup(arguments[index].UTF8String);
    posix_spawn_file_actions_t actions;
    posix_spawn_file_actions_init(&actions);
    posix_spawn_file_actions_adddup2(&actions, fds[1], STDOUT_FILENO);
    posix_spawn_file_actions_adddup2(&actions, fds[1], STDERR_FILENO);
    posix_spawn_file_actions_addclose(&actions, fds[0]);
    posix_spawn_file_actions_addclose(&actions, fds[1]);
    pid_t pid = 0;
    int spawnResult = posix_spawn(&pid, argv[0], &actions, NULL, argv, environ);
    posix_spawn_file_actions_destroy(&actions);
    for (NSUInteger index = 0; index < arguments.count; index++) free(argv[index]);
    free(argv);
    close(fds[1]);
    if (spawnResult != 0) {
        close(fds[0]);
        if (exitCode) *exitCode = spawnResult;
        if (errorMessage) *errorMessage = [NSString stringWithFormat:@"posix_spawn %@ lỗi %d: %s", arguments.firstObject, spawnResult, strerror(spawnResult)];
        return NO;
    }
    NSMutableData *data = [NSMutableData data];
    uint8_t buffer[1024]; ssize_t count = 0;
    while ((count = read(fds[0], buffer, sizeof(buffer))) > 0 && data.length < 65536) [data appendBytes:buffer length:(NSUInteger)count];
    close(fds[0]);
    int status = 0;
    if (waitpid(pid, &status, 0) < 0) {
        if (errorMessage) *errorMessage = [NSString stringWithFormat:@"waitpid lỗi errno %d: %s", errno, strerror(errno)];
        return NO;
    }
    NSString *output = [[NSString alloc] initWithData:data encoding:NSUTF8StringEncoding] ?: @"";
    if (outputMessage) *outputMessage = output;
    int code = WIFEXITED(status) ? WEXITSTATUS(status) : (WIFSIGNALED(status) ? 128 + WTERMSIG(status) : status);
    if (exitCode) *exitCode = code;
    if (code != 0 && errorMessage) *errorMessage = [NSString stringWithFormat:@"%@ thoát mã %d: %@", arguments.firstObject, code, output.length ? output : @"không có output"];
    return code == 0;
}

static NSString *H2FindExecutable(NSArray<NSString *> *candidates) {
    for (NSString *path in candidates) {
        if (access(path.fileSystemRepresentation, X_OK) == 0) return path;
    }
    return nil;
}

static NSString *H2RootHidePrefix(void) {
    char selfPath[1024] = {0};
    if (proc_pidpath(getpid(), selfPath, sizeof(selfPath)) <= 0) return nil;
    NSString *path = @(selfPath);
    NSRange marker = [path rangeOfString:@"/.jbroot-"];
    if (marker.location == NSNotFound) return nil;
    NSRange suffix = [[path substringFromIndex:NSMaxRange(marker)] rangeOfString:@"/"];
    if (suffix.location == NSNotFound) return nil;
    return [path substringToIndex:NSMaxRange(marker) + suffix.location];
}

static NSArray<NSString *> *H2ToolCandidates(NSString *name) {
    NSMutableArray<NSString *> *paths = [NSMutableArray arrayWithArray:@[
        [@"/sbin" stringByAppendingPathComponent:name],
        [@"/usr/sbin" stringByAppendingPathComponent:name],
        [@"/usr/bin" stringByAppendingPathComponent:name],
        [@"/var/jb/usr/sbin" stringByAppendingPathComponent:name],
        [@"/var/jb/usr/bin" stringByAppendingPathComponent:name],
        [@"/basebin" stringByAppendingPathComponent:name]
    ]];
    NSString *prefix = H2RootHidePrefix();
    if (prefix.length) {
        for (NSString *directory in @[@"sbin", @"usr/sbin", @"usr/bin", @"basebin"])
            [paths addObject:[[prefix stringByAppendingPathComponent:directory] stringByAppendingPathComponent:name]];
    }
    return paths;
}

// Resolve before changing routes or DNS. Pin the same address for the route and engine.
static NSString *H2ProxyIPv4(NSString *host) {
    if (!host.length || host.length > 253) return nil;
    struct in_addr address;
    if (inet_pton(AF_INET, host.UTF8String, &address) != 1) {
        NSCharacterSet *invalid = [[NSCharacterSet characterSetWithCharactersInString:
            @"abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789.-"] invertedSet];
        if ([host rangeOfCharacterFromSet:invalid].location != NSNotFound ||
            [host rangeOfCharacterFromSet:NSCharacterSet.letterCharacterSet].location == NSNotFound) return nil;
        struct addrinfo hints = {0}, *results = NULL;
        hints.ai_family = AF_INET;
        hints.ai_socktype = SOCK_STREAM;
        if (getaddrinfo(host.UTF8String, NULL, &hints, &results) != 0 || !results) return nil;
        address = ((struct sockaddr_in *)results->ai_addr)->sin_addr;
        freeaddrinfo(results);
    }
    char ip[INET_ADDRSTRLEN];
    return inet_ntop(AF_INET, &address, ip, sizeof(ip)) ? [NSString stringWithUTF8String:ip] : nil;
}

static BOOL H2RouteForAddress(NSString *address, NSString **gateway, NSString **interface, NSString **errorMessage) {
    NSArray<NSString *> *candidates = H2ToolCandidates(@"route");
    NSString *route = H2FindExecutable(candidates);
    if (!route.length) {
        if (errorMessage) *errorMessage = [NSString stringWithFormat:@"Không tìm thấy lệnh route của gói network-cmds. Hãy cài lại gói H2PHONE để Sileo cài dependency, rồi thử lại. Đã thử: %@", [candidates componentsJoinedByString:@", "]];
        return NO;
    }
    H2RouteExecutable = route;
    NSString *output = nil; NSString *runError = nil; int exitCode = 0;
    BOOL ran = H2RunCapture(@[route, @"-n", @"get", address], &output, &exitCode, &runError);
    NSString *foundGateway = nil; NSString *foundInterface = nil;
    for (NSString *raw in [output componentsSeparatedByCharactersInSet:NSCharacterSet.newlineCharacterSet]) {
        NSString *value = [raw stringByTrimmingCharactersInSet:NSCharacterSet.whitespaceAndNewlineCharacterSet];
        if ([value hasPrefix:@"gateway:"])
            foundGateway = [[value substringFromIndex:8] stringByTrimmingCharactersInSet:NSCharacterSet.whitespaceCharacterSet];
        else if ([value hasPrefix:@"interface:"])
            foundInterface = [[value substringFromIndex:10] stringByTrimmingCharactersInSet:NSCharacterSet.whitespaceCharacterSet];
    }
    if (gateway) *gateway = foundGateway;
    if (interface) *interface = foundInterface;
    if (foundGateway.length || foundInterface.length) return YES;
    NSString *detail = [output stringByTrimmingCharactersInSet:NSCharacterSet.whitespaceAndNewlineCharacterSet];
    if (!detail.length) detail = runError.length ? runError : @"lệnh không trả dữ liệu";
    if (errorMessage) *errorMessage = [NSString stringWithFormat:@"%@ -n get %@ không trả gateway/interface (exit %d, spawn %@): %@", route, address, exitCode, ran ? @"ok" : @"fail", detail];
    return NO;
}

static NSString *H2EscapeURLPart(NSString *value) {
    NSMutableCharacterSet *allowed = NSCharacterSet.URLUserAllowedCharacterSet.mutableCopy;
    [allowed removeCharactersInString:@":@/?#[]\"'\\"];
    return [value stringByAddingPercentEncodingWithAllowedCharacters:allowed] ?: @"";
}

static NSDictionary *H2NetworkServices(SCPreferencesRef preferences) {
    NSDictionary *value = (__bridge NSDictionary *)SCPreferencesGetValue(preferences, kSCPrefNetworkServices);
    return [value isKindOfClass:NSDictionary.class] ? value : nil;
}

static NSDictionary *H2NetworkEntity(NSDictionary *services, NSString *serviceID, CFStringRef entity) {
    if (![services isKindOfClass:NSDictionary.class] || ![serviceID isKindOfClass:NSString.class] || !entity) return nil;
    NSDictionary *service = [services[serviceID] isKindOfClass:NSDictionary.class] ? services[serviceID] : nil;
    NSDictionary *value = service[(__bridge NSString *)entity];
    return [value isKindOfClass:NSDictionary.class] ? value : nil;
}

static BOOL H2IsWiFiService(NSDictionary *services, NSString *serviceID) {
    NSDictionary *interface = H2NetworkEntity(services, serviceID, kSCEntNetInterface);
    return [interface[@"Type"] isEqualToString:@"IEEE80211"] ||
           [interface[@"Hardware"] isEqualToString:@"AirPort"] ||
           [interface[@"DeviceName"] isEqualToString:@"en0"];
}

static NSString *H2WiFiServiceID(SCPreferencesRef preferences, NSDictionary *services) {
    CFPropertyListRef currentSet = SCPreferencesGetValue(preferences, kSCPrefCurrentSet);
    if (currentSet && CFGetTypeID(currentSet) == CFStringGetTypeID()) {
        NSDictionary *set = (__bridge NSDictionary *)SCPreferencesPathGetValue(preferences, (CFStringRef)currentSet);
        NSDictionary *network = [set[@"Network"] isKindOfClass:NSDictionary.class] ? set[@"Network"] : nil;
        NSDictionary *setServices = [network[(__bridge NSString *)kSCCompService] isKindOfClass:NSDictionary.class]
            ? network[(__bridge NSString *)kSCCompService] : nil;
        for (NSString *serviceID in setServices) if (H2IsWiFiService(services, serviceID)) return serviceID;
    }
    for (NSString *serviceID in services) if (H2IsWiFiService(services, serviceID)) return serviceID;
    return nil;
}

static BOOL H2CommitNetworkServices(SCPreferencesRef preferences, NSDictionary *services, NSString **errorMessage) {
    if (!SCPreferencesSetValue(preferences, kSCPrefNetworkServices, (__bridge CFDictionaryRef)services) ||
        !SCPreferencesCommitChanges(preferences) || !SCPreferencesApplyChanges(preferences)) {
        if (errorMessage) *errorMessage = @"Không thể áp dụng DNS IPv4 cho Wi-Fi hiện tại.";
        return NO;
    }
    return YES;
}

static BOOL H2WriteDNSState(NSDictionary *state, NSString **errorMessage) {
    NSString *path = H2DNSStatePath();
    if (![NSFileManager.defaultManager createDirectoryAtPath:path.stringByDeletingLastPathComponent
                                 withIntermediateDirectories:YES attributes:@{NSFilePosixPermissions:@0700} error:nil]) {
        if (errorMessage) *errorMessage = @"Không tạo được vùng lưu trạng thái DNS.";
        return NO;
    }
    NSData *data = [NSPropertyListSerialization dataWithPropertyList:state format:NSPropertyListBinaryFormat_v1_0 options:0 error:nil];
    if (!data || ![data writeToFile:path options:NSDataWritingAtomic error:nil]) {
        if (errorMessage) *errorMessage = @"Không lưu được DNS gốc để khôi phục an toàn.";
        return NO;
    }
    chmod(path.fileSystemRepresentation, 0600);
    return YES;
}

static BOOL H2RestoreIPv4DNS(NSString **errorMessage) {
    NSString *path = H2DNSStatePath();
    NSDictionary *state = [NSDictionary dictionaryWithContentsOfFile:path];
    if (![state isKindOfClass:NSDictionary.class]) {
        BOOL missing = ![NSFileManager.defaultManager fileExistsAtPath:path];
        if (!missing && errorMessage) *errorMessage = @"File trạng thái DNS bị lỗi; không ghi đè cấu hình mạng.";
        return missing;
    }
    SCPreferencesRef preferences = SCPreferencesCreate(NULL, CFSTR("com.h2phone.tunnel-dns.restore"), NULL);
    if (!preferences || !SCPreferencesLock(preferences, FALSE)) {
        if (preferences) CFRelease(preferences);
        if (errorMessage) *errorMessage = @"Cấu hình mạng đang bận; chưa khôi phục được DNS gốc.";
        return NO;
    }
    NSDictionary *services = H2NetworkServices(preferences);
    NSString *serviceID = [state[@"serviceID"] isKindOfClass:NSString.class] ? state[@"serviceID"] : nil;
    NSDictionary *current = H2NetworkEntity(services, serviceID, kSCEntNetDNS);
    NSDictionary *applied = [state[@"applied"] isKindOfClass:NSDictionary.class] ? state[@"applied"] : nil;
    BOOL success = YES;
    if (services && serviceID && [current isEqualToDictionary:applied]) {
        NSMutableDictionary *updatedServices = [services mutableCopy];
        NSMutableDictionary *service = [updatedServices[serviceID] mutableCopy];
        if ([state[@"hadOriginal"] boolValue]) service[(__bridge NSString *)kSCEntNetDNS] = state[@"original"];
        else [service removeObjectForKey:(__bridge NSString *)kSCEntNetDNS];
        updatedServices[serviceID] = service;
        success = H2CommitNetworkServices(preferences, updatedServices, errorMessage);
    }
    if (success) [NSFileManager.defaultManager removeItemAtPath:path error:nil];
    SCPreferencesUnlock(preferences);
    CFRelease(preferences);
    return success;
}

static BOOL H2ApplyIPv4DNS(NSMutableArray<NSString *> *trace, NSString **errorMessage) {
    if ([NSFileManager.defaultManager fileExistsAtPath:H2DNSStatePath()] && !H2RestoreIPv4DNS(errorMessage)) return NO;
    SCPreferencesRef preferences = SCPreferencesCreate(NULL, CFSTR("com.h2phone.tunnel-dns.apply"), NULL);
    if (!preferences || !SCPreferencesLock(preferences, FALSE)) {
        if (preferences) CFRelease(preferences);
        if (errorMessage) *errorMessage = @"Cấu hình mạng đang bận; không thể chuyển DNS sang IPv4.";
        return NO;
    }
    NSDictionary *services = H2NetworkServices(preferences);
    NSString *serviceID = H2WiFiServiceID(preferences, services);
    NSDictionary *original = H2NetworkEntity(services, serviceID, kSCEntNetDNS);
    if (!services || !serviceID) {
        SCPreferencesUnlock(preferences); CFRelease(preferences);
        if (errorMessage) *errorMessage = @"Không tìm thấy dịch vụ Wi-Fi hiện tại để cấu hình DNS IPv4.";
        return NO;
    }
    NSMutableDictionary *applied = original ? [original mutableCopy] : [NSMutableDictionary dictionary];
    applied[@"ServerAddresses"] = @[@"1.1.1.1"];
    NSDictionary *state = @{ @"serviceID":serviceID, @"hadOriginal":@(original != nil), @"original":original ?: @{}, @"applied":applied };
    if (!H2WriteDNSState(state, errorMessage)) {
        SCPreferencesUnlock(preferences); CFRelease(preferences); return NO;
    }
    NSMutableDictionary *updatedServices = [services mutableCopy];
    NSMutableDictionary *service = [updatedServices[serviceID] mutableCopy];
    service[(__bridge NSString *)kSCEntNetDNS] = applied;
    updatedServices[serviceID] = service;
    BOOL success = H2CommitNetworkServices(preferences, updatedServices, errorMessage);
    if (!success) [NSFileManager.defaultManager removeItemAtPath:H2DNSStatePath() error:nil];
    SCPreferencesUnlock(preferences); CFRelease(preferences);
    H2Trace(trace, success, @"DNS Wi-Fi dùng resolver IPv4 qua TUN");
    return success;
}

static BOOL H2SkipDNSName(const uint8_t *packet, size_t length, size_t *offset) {
    while (*offset < length) {
        uint8_t labelLength = packet[*offset];
        if ((labelLength & 0xC0) == 0xC0) {
            if (*offset + 2 > length) return NO;
            *offset += 2;
            return YES;
        }
        (*offset)++;
        if (labelLength == 0) return YES;
        if (labelLength > 63 || *offset + labelLength > length) return NO;
        *offset += labelLength;
    }
    return NO;
}

static BOOL H2DNSResponseContainsVirtualIPv4(const uint8_t *packet, size_t length, uint16_t transactionID) {
    if (length < 12) return NO;
    uint16_t responseID = 0, flags = 0, questionCount = 0, answerCount = 0;
    memcpy(&responseID, packet, 2);
    memcpy(&flags, packet + 2, 2);
    memcpy(&questionCount, packet + 4, 2);
    memcpy(&answerCount, packet + 6, 2);
    if (ntohs(responseID) != transactionID || (ntohs(flags) & 0x800F) != 0x8000 || ntohs(answerCount) == 0) return NO;
    size_t offset = 12;
    for (uint16_t index = 0; index < ntohs(questionCount); index++) {
        if (!H2SkipDNSName(packet, length, &offset) || offset + 4 > length) return NO;
        offset += 4;
    }
    for (uint16_t index = 0; index < ntohs(answerCount); index++) {
        if (!H2SkipDNSName(packet, length, &offset) || offset + 10 > length) return NO;
        uint16_t type = 0, recordClass = 0, dataLength = 0;
        memcpy(&type, packet + offset, 2);
        memcpy(&recordClass, packet + offset + 2, 2);
        memcpy(&dataLength, packet + offset + 8, 2);
        offset += 10;
        dataLength = ntohs(dataLength);
        if (offset + dataLength > length) return NO;
        if (ntohs(type) == 1 && ntohs(recordClass) == 1 && dataLength == 4) {
            uint32_t address = 0;
            memcpy(&address, packet + offset, 4);
            if ((ntohl(address) & 0xFFFE0000U) == 0xC6120000U) return YES;
        }
        offset += dataLength;
    }
    return NO;
}

static BOOL H2ProbeVirtualDNS(void) {
    uint16_t transactionID = arc4random_uniform(UINT16_MAX);
    NSString *hostname = [NSString stringWithFormat:@"h2-ready-%@.com", NSUUID.UUID.UUIDString.lowercaseString];
    NSMutableData *query = [NSMutableData data];
    uint16_t header[] = {htons(transactionID), htons(0x0100), htons(1), 0, 0, 0};
    [query appendBytes:header length:sizeof(header)];
    for (NSString *label in [hostname componentsSeparatedByString:@"."]) {
        NSData *encoded = [label dataUsingEncoding:NSUTF8StringEncoding];
        if (encoded.length == 0 || encoded.length > 63) return NO;
        uint8_t labelLength = (uint8_t)encoded.length;
        [query appendBytes:&labelLength length:1];
        [query appendData:encoded];
    }
    const uint8_t suffix[] = {0, 0, 1, 0, 1};
    [query appendBytes:suffix length:sizeof(suffix)];

    int fd = socket(AF_INET, SOCK_DGRAM, IPPROTO_UDP);
    if (fd < 0) return NO;
    struct timeval timeout = {.tv_sec = 0, .tv_usec = 250000};
    setsockopt(fd, SOL_SOCKET, SO_RCVTIMEO, &timeout, sizeof(timeout));
    setsockopt(fd, SOL_SOCKET, SO_SNDTIMEO, &timeout, sizeof(timeout));
    struct sockaddr_in resolver = {0};
    resolver.sin_len = sizeof(resolver);
    resolver.sin_family = AF_INET;
    resolver.sin_port = htons(53);
    inet_pton(AF_INET, "1.1.1.1", &resolver.sin_addr);
    ssize_t sent = sendto(fd, query.bytes, query.length, 0, (struct sockaddr *)&resolver, sizeof(resolver));
    uint8_t response[4096];
    ssize_t received = sent == (ssize_t)query.length ? recv(fd, response, sizeof(response), 0) : -1;
    close(fd);
    return received > 0 && H2DNSResponseContainsVirtualIPv4(response, (size_t)received, transactionID);
}

static BOOL H2WaitForVirtualDNS(NSMutableArray<NSString *> *trace, NSString **errorMessage) {
    for (NSUInteger attempt = 1; attempt <= 12; attempt++) {
        if (atomic_load(&H2EngineExited)) break;
        if (H2ProbeVirtualDNS()) {
            H2Trace(trace, YES, @"virtual DNS sẵn sàng sau lần thử %lu", (unsigned long)attempt);
            return YES;
        }
        usleep(100000);
    }
    if (errorMessage) *errorMessage = @"DNS qua TUN chưa sẵn sàng sau thời gian chờ; đã hủy kết nối để không fallback IP gốc.";
    return NO;
}

static void H2CleanupRoutes(void) {
    NSString *route = H2RouteExecutable ?: @"/sbin/route";
    if (H2TunnelInterface.length) {
        H2Run(@[route, @"delete", @"-net", @"0.0.0.0/1", @"-interface", H2TunnelInterface], nil);
        H2Run(@[route, @"delete", @"-net", @"128.0.0.0/1", @"-interface", H2TunnelInterface], nil);
        H2Run(@[route, @"delete", @"-inet6", @"-net", @"::/1", @"-interface", H2TunnelInterface], nil);
        H2Run(@[route, @"delete", @"-inet6", @"-net", @"8000::/1", @"-interface", H2TunnelInterface], nil);
    }
    if (H2ProxyAddress.length && H2ProxyGateway.length)
        H2Run(@[route, @"delete", @"-host", H2ProxyAddress, H2ProxyGateway], nil);
    else if (H2ProxyAddress.length && H2ProxyInterface.length)
        H2Run(@[route, @"delete", @"-host", H2ProxyAddress, @"-interface", H2ProxyInterface], nil);
    if (H2TunnelFD >= 0) { close(H2TunnelFD); H2TunnelFD = -1; }
    H2RestoreIPv4DNS(nil);
    H2TunnelInterface = nil; H2ProxyAddress = nil; H2ProxyGateway = nil; H2ProxyInterface = nil;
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
- (void)startProxyType:(NSString *)type host:(NSString *)configuredHost port:(NSNumber *)port username:(NSString *)username password:(NSString *)password reply:(void (^)(BOOL, NSString *))reply {
    dispatch_async(H2TunnelQueue, ^{
        NSMutableArray<NSString *> *trace = [NSMutableArray array];
        char daemonPath[1024] = {0}; proc_pidpath(getpid(), daemonPath, sizeof(daemonPath));
        H2Trace(trace, YES, @"daemon uid=%d euid=%d path=%s", getuid(), geteuid(), daemonPath);
        if (H2EngineRunning || H2TunnelFD >= 0) { H2Trace(trace, NO, @"TUN đã chạy"); reply(NO, H2TraceReply(trace, @"TUN đang chạy.")); return; }
        if (port.integerValue < 1 || port.integerValue > 65535) { H2Trace(trace, NO, @"port không hợp lệ"); reply(NO, H2TraceReply(trace, @"Port proxy không hợp lệ.")); return; }
        NSString *host = H2ProxyIPv4(configuredHost);
        if (!host) {
            reply(NO, H2TraceReply(trace, @"Không tìm được IPv4 cho máy chủ proxy. Kiểm tra tên miền hoặc địa chỉ IPv4 và kết nối mạng."));
            return;
        }
        H2Trace(trace, YES, @"Proxy %@ → %@:%@", configuredHost, host, port);
        NSString *gateway = nil; NSString *upstreamInterface = nil; NSString *error = nil;
        if (!H2RouteForAddress(host, &gateway, &upstreamInterface, &error)) { H2Trace(trace, NO, @"dò route: %@", error); reply(NO, H2TraceReply(trace, error)); return; }
        H2Trace(trace, YES, @"route=%@ gateway=%@ interface=%@", H2RouteExecutable, gateway ?: @"-", upstreamInterface ?: @"-");
        NSArray<NSString *> *ifconfigCandidates = H2ToolCandidates(@"ifconfig");
        H2IfconfigExecutable = H2FindExecutable(ifconfigCandidates);
        if (!H2IfconfigExecutable.length) {
            error = [NSString stringWithFormat:@"Không tìm thấy lệnh ifconfig của gói network-cmds. Hãy cài lại gói H2PHONE để Sileo cài dependency, rồi thử lại. Đã thử: %@", [ifconfigCandidates componentsJoinedByString:@", "]];
            H2Trace(trace, NO, @"dò ifconfig: %@", error); reply(NO, H2TraceReply(trace, error));
            return;
        }
        H2Trace(trace, YES, @"ifconfig=%@", H2IfconfigExecutable);
        int fd = -1; NSString *interface = nil;
        if (!H2CreateUTUN(&fd, &interface, &error)) { H2Trace(trace, NO, @"tạo utun: %@", error); reply(NO, H2TraceReply(trace, error)); return; }
        H2Trace(trace, YES, @"đã tạo %@ fd=%d", interface, fd);
        H2TunnelFD = fd; H2TunnelInterface = interface; H2ProxyAddress = host; H2ProxyGateway = gateway; H2ProxyInterface = gateway.length ? nil : upstreamInterface;
        NSString *route = H2RouteExecutable ?: @"/sbin/route";
        NSArray<NSString *> *bypassArguments = gateway.length
            ? @[route, @"add", @"-host", host, gateway]
            : @[route, @"add", @"-host", host, @"-interface", upstreamInterface];
        if (!H2RunTraced(@[H2IfconfigExecutable, interface, @"10.8.0.2", @"10.8.0.1", @"netmask", @"255.255.255.255", @"mtu", @"1500", @"up"], trace, &error) ||
            !H2RunTraced(@[H2IfconfigExecutable, interface, @"inet6", @"fd00::2", @"fd00::1", @"prefixlen", @"128"], trace, &error) ||
            !H2RunTraced(bypassArguments, trace, &error) ||
            !H2RunTraced(@[route, @"add", @"-net", @"0.0.0.0/1", @"-interface", interface], trace, &error) ||
            !H2RunTraced(@[route, @"add", @"-net", @"128.0.0.0/1", @"-interface", interface], trace, &error) ||
            !H2RunTraced(@[route, @"add", @"-inet6", @"-net", @"::/1", @"-interface", interface], trace, &error) ||
            !H2RunTraced(@[route, @"add", @"-inet6", @"-net", @"8000::/1", @"-interface", interface], trace, &error)) {
            H2Trace(trace, NO, @"cấu hình interface/route: %@", error ?: @"không rõ"); H2CleanupRoutes(); reply(NO, H2TraceReply(trace, error ?: @"Không cấu hình được route TUN.")); return;
        }
        H2Trace(trace, YES, @"đã cấu hình %@ và split-default route IPv4/IPv6", interface);
        if (!H2ApplyIPv4DNS(trace, &error)) {
            H2Trace(trace, NO, @"cấu hình DNS IPv4: %@", error ?: @"không rõ");
            H2CleanupRoutes(); reply(NO, H2TraceReply(trace, error ?: @"Không cấu hình được DNS IPv4.")); return;
        }
        NSString *scheme = [type isEqualToString:@"socks5"] ? @"socks5" : @"http";
        NSString *credentials = username.length && password.length ? [NSString stringWithFormat:@"%@:%@@", H2EscapeURLPart(username), H2EscapeURLPart(password)] : @"";
        NSString *proxyURL = [NSString stringWithFormat:@"%@://%@%@:%@", scheme, credentials, host, port];
        NSString *args = [NSString stringWithFormat:@"tun2proxy --tun-fd %d --close-fd-on-drop false --proxy \"%@\" --dns virtual --tcp-mss 1360 --verbosity info", fd, proxyURL];
        H2EngineRunning = YES;
        H2FailedClosed = NO;
        H2StopRequested = NO;
        H2LastStatusMessage = nil;
        atomic_store(&H2EngineExited, false);
        atomic_store(&H2EngineExitCode, 0);
        H2Trace(trace, YES, @"khởi chạy tun2proxy loại %@ (xác thực: %@)", scheme, username.length ? @"có" : @"không");
        dispatch_async(dispatch_get_global_queue(QOS_CLASS_USER_INITIATED, 0), ^{
            int result = tun2proxy_run_with_cli_args(args.UTF8String, 1500, true);
            atomic_store(&H2EngineExitCode, result);
            atomic_store(&H2EngineExited, true);
            dispatch_async(H2TunnelQueue, ^{
                H2EngineRunning = NO;
                if (H2StopRequested) {
                    H2FailedClosed = NO;
                    H2CleanupRoutes();
                    H2LastStatusMessage = nil;
                } else {
                    H2FailedClosed = YES;
                    H2LastStatusMessage = [NSString stringWithFormat:@"tun2proxy đã dừng ngoài dự kiến (mã %d). Mạng đang bị chặn để không fallback về IP gốc; hãy nhấn Ngắt kết nối proxy để khôi phục mạng.", result];
                }
                H2StopRequested = NO;
                if (result != 0) NSLog(@"H2TunnelDaemon: tun2proxy stopped %d", result);
            });
        });
        usleep(100000);
        if (atomic_load(&H2EngineExited)) {
            int result = atomic_load(&H2EngineExitCode);
            H2StopRequested = YES;
            H2EngineRunning = NO;
            H2Trace(trace, NO, @"tun2proxy thoát ngay với mã %d", result);
            H2CleanupRoutes();
            reply(NO, H2TraceReply(trace, [NSString stringWithFormat:@"tun2proxy không duy trì được phiên chạy (mã %d).", result]));
            return;
        }
        if (!H2WaitForVirtualDNS(trace, &error)) {
            H2StopRequested = YES;
            tun2proxy_stop();
            H2EngineRunning = NO;
            H2Trace(trace, NO, @"kiểm tra DNS: %@", error);
            H2CleanupRoutes();
            reply(NO, H2TraceReply(trace, error));
            return;
        }
        reply(YES, H2TraceReply(trace, [NSString stringWithFormat:@"TUN %@ đang proxy IPv4 TCP/DNS; IPv6 và UDP/QUIC bị chặn để không fallback IP gốc.", interface]));
    });
}
- (void)stopTunnelWithReply:(void (^)(BOOL, NSString *))reply {
    dispatch_async(H2TunnelQueue, ^{ H2StopRequested = YES; if (H2EngineRunning) tun2proxy_stop(); H2EngineRunning = NO; H2FailedClosed = NO; H2LastStatusMessage = nil; H2CleanupRoutes(); reply(YES, @"Đã dừng TUN và khôi phục route."); });
}
- (void)tunnelStatusWithReply:(void (^)(BOOL, NSString *))reply {
    dispatch_async(H2TunnelQueue, ^{
        BOOL protected = H2EngineRunning || H2FailedClosed;
        NSString *message = H2EngineRunning ? @"" : (H2LastStatusMessage ?: @"");
        if (!H2EngineRunning) H2LastStatusMessage = nil;
        reply(protected, message);
    });
}
@end

int main(int argc, char *argv[]) {
    @autoreleasepool {
        H2RestoreIPv4DNS(nil);
        H2TunnelQueue = dispatch_queue_create("com.h2phone.tunnel-daemon.state", DISPATCH_QUEUE_SERIAL);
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
