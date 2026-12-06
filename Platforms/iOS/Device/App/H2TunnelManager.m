#import "H2TunnelManager.h"
#import "H2TunnelDaemonProtocol.h"

static NSString * const H2TunnelServiceName = @"com.h2phone.tunnel-daemon";
static NSMutableArray<NSString *> *H2TunnelLog;

static void H2TunnelLogReset(void) { @synchronized (H2TunnelManager.class) { H2TunnelLog = [NSMutableArray array]; } }
static void H2TunnelLogAppend(NSString *line) {
    if (!line.length) return;
    @synchronized (H2TunnelManager.class) {
        if (!H2TunnelLog) H2TunnelLog = [NSMutableArray array];
        [H2TunnelLog addObject:line];
    }
}

@implementation H2TunnelManager

+ (NSXPCConnection *)connectionWithOptions:(NSXPCConnectionOptions)options {
    NSXPCConnection *connection = [[NSXPCConnection alloc] initWithMachServiceName:H2TunnelServiceName options:options];
    connection.remoteObjectInterface = [NSXPCInterface interfaceWithProtocol:@protocol(H2TunnelDaemonProtocol)];
    [connection resume];
    return connection;
}

+ (void)withOptions:(NSXPCConnectionOptions)options operation:(void (^)(id<H2TunnelDaemonProtocol>, NSXPCConnection *))operation failure:(void (^)(NSString *))failure {
    NSXPCConnection *connection = [self connectionWithOptions:options];
    id proxy = [connection remoteObjectProxyWithErrorHandler:^(NSError *error) {
        [connection invalidate];
        failure(error.localizedDescription ?: @"Không kết nối được H2TunnelDaemon.");
    }];
    operation(proxy, connection);
}

+ (void)startType:(NSString *)type host:(NSString *)host port:(NSString *)port username:(NSString *)username password:(NSString *)password completion:(void (^)(BOOL, NSString * _Nullable))completion {
    H2TunnelLogAppend([NSString stringWithFormat:@"[INFO] Kết nối %@ %@:%@ (xác thực: %@)", type, host, port, username.length ? @"có" : @"không"]);
    H2TunnelLogAppend(@"[INFO] XPC: thử domain user");
    [self withOptions:0 operation:^(id<H2TunnelDaemonProtocol> proxy, NSXPCConnection *connection) {
        [proxy startProxyType:type host:host port:@(port.integerValue) username:username password:password reply:^(BOOL success, NSString *message) { H2TunnelLogAppend(message); [connection invalidate]; completion(success, message); }];
    } failure:^(NSString *firstError) {
        H2TunnelLogAppend([@"[FAIL] XPC user: " stringByAppendingString:firstError]);
        H2TunnelLogAppend(@"[INFO] XPC: thử domain system");
        [self withOptions:NSXPCConnectionPrivileged operation:^(id<H2TunnelDaemonProtocol> proxy, NSXPCConnection *connection) {
            [proxy startProxyType:type host:host port:@(port.integerValue) username:username password:password reply:^(BOOL success, NSString *message) { H2TunnelLogAppend(message); [connection invalidate]; completion(success, message); }];
        } failure:^(NSString *secondError) { H2TunnelLogAppend([@"[FAIL] XPC system: " stringByAppendingString:secondError]); completion(NO, secondError.length ? secondError : firstError); }];
    }];
}

+ (void)stopWithCompletion:(void (^)(BOOL, NSString * _Nullable))completion {
    [self withOptions:0 operation:^(id<H2TunnelDaemonProtocol> proxy, NSXPCConnection *connection) {
        [proxy stopTunnelWithReply:^(BOOL success, NSString *message) { [connection invalidate]; completion(success, message); }];
    } failure:^(NSString *message) { completion(NO, message); }];
}

+ (void)statusWithCompletion:(void (^)(BOOL, BOOL, NSString * _Nullable))completion {
    [self withOptions:0 operation:^(id<H2TunnelDaemonProtocol> proxy, NSXPCConnection *connection) {
        [proxy tunnelStatusWithReply:^(BOOL connected, NSString *message) { if (message.length) H2TunnelLogAppend([@"[FAIL] " stringByAppendingString:message]); [connection invalidate]; completion(connected, NO, message); }];
    } failure:^(NSString *message) { completion(NO, NO, message); }];
}

+ (NSString *)diagnosticLog { @synchronized (H2TunnelManager.class) { return H2TunnelLog.count ? [H2TunnelLog componentsJoinedByString:@"\n"] : @""; } }
+ (void)clearDiagnosticLog { H2TunnelLogReset(); }
+ (void)appendDiagnosticLog:(NSString *)line { H2TunnelLogAppend(line); }

@end
