#import "H2AgentRouter.h"
#import "H2AgentCredentials.h"
#import "H2ConfigManager.h"
#import "H2ProxyConfigService.h"
#import "H2SystemWiFiProxyClient.h"
#import "H2ScreenCapture.h"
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

    if ([method isEqualToString:@"screen.start"]) {
        NSNumber *port = params[@"port"] ?: @29483;
        NSNumber *fps = params[@"fps"] ?: @30;
        if (![port isKindOfClass:NSNumber.class] || ![fps isKindOfClass:NSNumber.class] ||
            port.intValue < 1024 || port.intValue > 65535 || fps.intValue < 1 || fps.intValue > 30)
            return Error(requestID, -32602, @"Port hoặc fps không hợp lệ.");
        NSDictionary *capabilities = [[H2ScreenCapture sharedInstance] capabilities];
        if (![capabilities[@"capture"] boolValue])
            return Error(requestID, 501, capabilities[@"reason"] ?: @"Thiết bị chưa có backend screen capture tương thích.");
        if ([[H2ScreenCapture sharedInstance] isCapturing])
            return Error(requestID, 400, @"Screen capture đang chạy.");
        if (![[H2ScreenCapture sharedInstance] startCaptureOnPort:port.intValue fps:fps.intValue])
            return Error(requestID, 500, @"Không thể khởi động screen capture.");
        return Result(requestID, @{ @"capturing": @YES, @"port": port, @"fps": fps });
    }

    if ([method isEqualToString:@"screen.capabilities"])
        return Result(requestID, [[H2ScreenCapture sharedInstance] capabilities]);

    if ([method isEqualToString:@"screen.stop"]) {
        [[H2ScreenCapture sharedInstance] stopCapture];
        return Result(requestID, @{ @"capturing": @NO });
    }

    if ([method isEqualToString:@"screen.status"]) {
        BOOL capturing = [[H2ScreenCapture sharedInstance] isCapturing];
        return Result(requestID, @{ @"capturing": @(capturing) });
    }

    if ([method isEqualToString:@"screen.control"]) {
        NSString *action = params[@"action"];
        if (![[H2ScreenCapture sharedInstance] isCapturing])
            return Error(requestID, 400, @"Screen capture chưa chạy.");

        if ([action isEqualToString:@"tap"]) {
            NSNumber *x = params[@"x"], *y = params[@"y"];
            if (![x isKindOfClass:NSNumber.class] || ![y isKindOfClass:NSNumber.class])
                return Error(requestID, -32602, @"Tọa độ không hợp lệ.");
            if (![[H2ScreenCapture sharedInstance] sendTouchEvent:0 x:x.floatValue y:y.floatValue])
                return Error(requestID, 501, @"Thiết bị chưa có backend HID tương thích.");
            return Result(requestID, @{ @"action": @"tap" });
        }

        if ([action isEqualToString:@"swipe"]) {
            NSNumber *startX = params[@"startX"], *startY = params[@"startY"];
            NSNumber *endX = params[@"endX"], *endY = params[@"endY"];
            NSNumber *duration = params[@"duration"] ?: @0.3;
            if (![startX isKindOfClass:NSNumber.class] || ![startY isKindOfClass:NSNumber.class] ||
                ![endX isKindOfClass:NSNumber.class] || ![endY isKindOfClass:NSNumber.class] ||
                ![duration isKindOfClass:NSNumber.class])
                return Error(requestID, -32602, @"Tọa độ không hợp lệ.");
            if (![[H2ScreenCapture sharedInstance] sendSwipeEvent:startX.floatValue startY:startY.floatValue
                                                              endX:endX.floatValue endY:endY.floatValue duration:duration.floatValue])
                return Error(requestID, 501, @"Thiết bị chưa có backend HID tương thích.");
            return Result(requestID, @{ @"action": @"swipe" });
        }

        if ([action isEqualToString:@"text"]) {
            NSString *text = params[@"text"];
            if (![text isKindOfClass:NSString.class])
                return Error(requestID, -32602, @"Text không hợp lệ.");
            if (![[H2ScreenCapture sharedInstance] sendTextInput:text])
                return Error(requestID, 501, @"Thiết bị chưa có backend nhập liệu tương thích.");
            return Result(requestID, @{ @"action": @"text" });
        }

        return Error(requestID, -32602, @"Action không hợp lệ.");
    }

    return Error(requestID, -32601, @"Không hỗ trợ method này.");
}

@end
