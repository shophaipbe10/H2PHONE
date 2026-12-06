#import "H2TunnelManager.h"
#import "H2TunnelDaemonProtocol.h"

static NSString * const H2TunnelServiceName = @"com.h2phone.tunnel-daemon";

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
    [self withOptions:0 operation:^(id<H2TunnelDaemonProtocol> proxy, NSXPCConnection *connection) {
        [proxy startProxyType:type host:host port:@(port.integerValue) username:username password:password reply:^(BOOL success, NSString *message) { [connection invalidate]; completion(success, message); }];
    } failure:^(NSString *firstError) {
        [self withOptions:NSXPCConnectionPrivileged operation:^(id<H2TunnelDaemonProtocol> proxy, NSXPCConnection *connection) {
            [proxy startProxyType:type host:host port:@(port.integerValue) username:username password:password reply:^(BOOL success, NSString *message) { [connection invalidate]; completion(success, message); }];
        } failure:^(NSString *secondError) { completion(NO, secondError.length ? secondError : firstError); }];
    }];
}

+ (void)stopWithCompletion:(void (^)(BOOL, NSString * _Nullable))completion {
    [self withOptions:0 operation:^(id<H2TunnelDaemonProtocol> proxy, NSXPCConnection *connection) {
        [proxy stopTunnelWithReply:^(BOOL success, NSString *message) { [connection invalidate]; completion(success, message); }];
    } failure:^(NSString *message) { completion(NO, message); }];
}

+ (void)statusWithCompletion:(void (^)(BOOL, BOOL, NSString * _Nullable))completion {
    [self withOptions:0 operation:^(id<H2TunnelDaemonProtocol> proxy, NSXPCConnection *connection) {
        [proxy tunnelStatusWithReply:^(BOOL connected, NSString *message) { [connection invalidate]; completion(connected, NO, message); }];
    } failure:^(NSString *message) { completion(NO, NO, message); }];
}

+ (NSString *)diagnosticLog { return @""; }
+ (void)clearDiagnosticLog {}

@end
