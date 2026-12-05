#import "H2AgentRouter.h"
#import "H2AgentCredentials.h"
#import "H2ConfigManager.h"
#import "H2ProxyConfigService.h"
#import "H2SystemWiFiProxyClient.h"
#import <sys/utsname.h>

static NSDictionary *Result(id requestID, id result) {
    return @{ @"jsonrpc": @"2.0", @"id": requestID ?: NSNull.null, @"result": result ?: NSNull.null };
}

static NSDictionary *Error(id requestID, NSInteger code, NSString *message) {
    return @{ @"jsonrpc": @"2.0", @"id": requestID ?: NSNull.null,
              @"error": @{ @"code": @(code), @"message": message ?: @"Lỗi không xác định" } };
}

@implementation H2AgentRouter

+ (NSDictionary<NSString *,id> *)responseForRequest:(NSDictionary<NSString *,id> *)request {
    id requestID = request[@"id"];
    NSString *method = request[@"method"];
    NSDictionary *params = [request[@"params"] isKindOfClass:NSDictionary.class] ? request[@"params"] : @{};
    if (![method isKindOfClass:NSString.class]) return Error(requestID, -32600, @"Request không hợp lệ.");

    if ([method isEqualToString:@"pair"]) {
        if (![H2AgentCredentials pairingCodeMatches:params[@"code"]]) return Error(requestID, 401, @"Mã ghép đôi không đúng.");
        return Result(requestID, @{ @"token": H2AgentCredentials.current[@"token"], @"device": NSProcessInfo.processInfo.hostName ?: @"iPhone" });
    }

    if (![H2AgentCredentials tokenMatches:request[@"token"]]) return Error(requestID, 401, @"Chưa xác thực.");
    if ([method isEqualToString:@"health"]) return Result(requestID, @{ @"ok": @YES, @"protocol": @1, @"agent": @"Agent" });

    if ([method isEqualToString:@"device.info"]) {
        struct utsname info = {0}; uname(&info);
        return Result(requestID, @{
            @"name": NSProcessInfo.processInfo.hostName ?: @"iPhone",
            @"systemName": @"iOS",
            @"systemVersion": NSProcessInfo.processInfo.operatingSystemVersionString ?: @"",
            @"machine": [NSString stringWithUTF8String:info.machine] ?: @"",
        });
    }
    if ([method isEqualToString:@"config.get"]) return Result(requestID, H2ConfigManager.sharedManager.snapshot);
    if ([method isEqualToString:@"logs.read"]) return Result(requestID, H2ConfigManager.sharedManager.recentLogs);

    if ([method isEqualToString:@"apps.setFake"]) {
        NSString *bundleID = params[@"bundleID"];
        NSNumber *enabled = params[@"enabled"];
        if (![bundleID isKindOfClass:NSString.class] || bundleID.length == 0 || ![enabled isKindOfClass:NSNumber.class])
            return Error(requestID, -32602, @"bundleID hoặc enabled không hợp lệ.");
        NSError *error = nil;
        if (![H2ConfigManager.sharedManager setAppEnabled:enabled.boolValue bundleID:bundleID error:&error])
            return Error(requestID, 500, error.localizedDescription ?: @"Không cập nhật được ứng dụng.");
        return Result(requestID, @{ @"bundleID": bundleID, @"enabled": enabled });
    }

    if ([method isEqualToString:@"proxy.status"]) return Result(requestID, H2ProxyConfigService.configuration);
    if ([method isEqualToString:@"proxy.connect"]) {
        NSString *type = params[@"type"] ?: @"http";
        NSString *host = params[@"host"];
        NSNumber *port = params[@"port"];
        NSString *username = params[@"username"] ?: @"";
        NSString *password = params[@"password"] ?: @"";
        if (![host isKindOfClass:NSString.class] || host.length == 0 || ![port isKindOfClass:NSNumber.class])
            return Error(requestID, -32602, @"Host hoặc port không hợp lệ.");
        [H2SystemWiFiProxyClient setPreferXPC:YES];
        NSString *failure = nil;
        if (![H2SystemWiFiProxyClient applyType:type host:host port:port.stringValue username:username password:password errorMessage:&failure])
            return Error(requestID, 500, failure ?: @"Không thể kết nối proxy.");
        NSDictionary *config = @{ @"schema": @1, @"enabled": @YES, @"allApps": @NO, @"systemWiFi": @YES,
                                  @"type": type, @"host": host, @"port": port, @"username": username,
                                  @"password": password, @"bundleIDs": @[] };
        [H2ProxyConfigService saveConfiguration:config failureMessage:nil];
        return Result(requestID, @{ @"connected": @YES });
    }
    if ([method isEqualToString:@"proxy.disconnect"]) {
        [H2SystemWiFiProxyClient setPreferXPC:YES];
        NSString *failure = nil;
        if (![H2SystemWiFiProxyClient restoreWithErrorMessage:&failure]) return Error(requestID, 500, failure ?: @"Không thể ngắt proxy.");
        NSMutableDictionary *config = [H2ProxyConfigService.configuration mutableCopy];
        config[@"enabled"] = @NO; config[@"systemWiFi"] = @NO;
        [H2ProxyConfigService saveConfiguration:config failureMessage:nil];
        return Result(requestID, @{ @"connected": @NO });
    }
    return Error(requestID, -32601, @"Không hỗ trợ method này.");
}

@end
