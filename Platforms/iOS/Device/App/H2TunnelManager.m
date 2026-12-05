#import "H2TunnelManager.h"
#import <NetworkExtension/NetworkExtension.h>

static NSString * const H2TunnelBundleIdentifier = @"com.h2phone.app.tunnel-provider";
static NSString * const H2LegacyTunnelBundleIdentifier = @"com.h2phone.tunnel-provider";
static NSString * const H2TunnelDescription = @"H2PHONE Proxy";
static NSString * const H2TunnelLogPath = @"/var/mobile/Library/Preferences/com.h2phone.tunnel.log";

@interface H2TunnelManager ()
+ (void)waitForManager:(NETunnelProviderManager *)manager connected:(BOOL)expected attempt:(NSUInteger)attempt completion:(void (^)(BOOL success, NSString * _Nullable message))completion;
+ (void)reportStartFailureForManager:(NETunnelProviderManager *)manager completion:(void (^)(BOOL success, NSString * _Nullable message))completion;
@end

@implementation H2TunnelManager

+ (void)loadManager:(void (^)(NETunnelProviderManager * _Nullable, NSError * _Nullable))completion {
    [NETunnelProviderManager loadAllFromPreferencesWithCompletionHandler:^(NSArray<NETunnelProviderManager *> *managers, NSError *error) {
        if (error) { completion(nil, error); return; }
        for (NETunnelProviderManager *manager in managers) {
            NETunnelProviderProtocol *protocol = (NETunnelProviderProtocol *)manager.protocolConfiguration;
            if ([protocol.providerBundleIdentifier isEqualToString:H2TunnelBundleIdentifier] ||
                [protocol.providerBundleIdentifier isEqualToString:H2LegacyTunnelBundleIdentifier]) {
                completion(manager, nil);
                return;
            }
        }
        completion(nil, nil);
    }];
}

+ (NSString *)escaped:(NSString *)value {
    NSMutableCharacterSet *allowed = [NSCharacterSet URLUserAllowedCharacterSet].mutableCopy;
    [allowed removeCharactersInString:@":@/?#[]"];
    return [value stringByAddingPercentEncodingWithAllowedCharacters:allowed] ?: @"";
}

+ (NSString *)proxyURLForType:(NSString *)type host:(NSString *)host port:(NSString *)port username:(NSString *)username password:(NSString *)password {
    NSString *scheme = [type isEqualToString:@"socks5"] ? @"socks5" : @"http";
    NSString *authority = host;
    if ([host containsString:@":"] && ![host hasPrefix:@"["]) authority = [NSString stringWithFormat:@"[%@]", host];
    NSString *credentials = @"";
    if (username.length && password.length) {
        credentials = [NSString stringWithFormat:@"%@:%@@", [self escaped:username], [self escaped:password]];
    }
    return [NSString stringWithFormat:@"%@://%@%@:%@", scheme, credentials, authority, port];
}

+ (void)startType:(NSString *)type host:(NSString *)host port:(NSString *)port username:(NSString *)username password:(NSString *)password completion:(void (^)(BOOL, NSString * _Nullable))completion {
    [self clearDiagnosticLog];
    NSString *proxyURL = [self proxyURLForType:type host:host port:port username:username password:password];
    [self loadManager:^(NETunnelProviderManager *existing, NSError *loadError) {
        if (loadError) { completion(NO, loadError.localizedDescription); return; }
        NETunnelProviderManager *manager = existing ?: [[NETunnelProviderManager alloc] init];
        NETunnelProviderProtocol *protocol = [[NETunnelProviderProtocol alloc] init];
        protocol.providerBundleIdentifier = H2TunnelBundleIdentifier;
        protocol.serverAddress = host;
        protocol.providerConfiguration = @{ @"proxyURL": proxyURL };
        manager.protocolConfiguration = protocol;
        manager.localizedDescription = H2TunnelDescription;
        manager.enabled = YES;
        [manager saveToPreferencesWithCompletionHandler:^(NSError *saveError) {
            if (saveError) { completion(NO, saveError.localizedDescription); return; }
            [manager loadFromPreferencesWithCompletionHandler:^(NSError *reloadError) {
                if (reloadError) { completion(NO, reloadError.localizedDescription); return; }
                NSError *startError = nil;
                BOOL started = [manager.connection startVPNTunnelAndReturnError:&startError];
                if (!started || startError) { completion(NO, startError.localizedDescription); return; }
                [self waitForManager:manager connected:YES attempt:0 completion:completion];
            }];
        }];
    }];
}

+ (void)stopWithCompletion:(void (^)(BOOL, NSString * _Nullable))completion {
    [self loadManager:^(NETunnelProviderManager *manager, NSError *error) {
        if (error) { completion(NO, error.localizedDescription); return; }
        if (!manager) { completion(YES, nil); return; }
        [manager.connection stopVPNTunnel];
        [self waitForManager:manager connected:NO attempt:0 completion:completion];
    }];
}

+ (void)waitForManager:(NETunnelProviderManager *)manager connected:(BOOL)expected attempt:(NSUInteger)attempt completion:(void (^)(BOOL, NSString * _Nullable))completion {
    NEVPNStatus status = manager.connection.status;
    if (expected && status == NEVPNStatusConnected) { completion(YES, nil); return; }
    if (!expected && (status == NEVPNStatusDisconnected || status == NEVPNStatusInvalid)) { completion(YES, nil); return; }
    if (expected && attempt >= 2 && (status == NEVPNStatusDisconnected || status == NEVPNStatusInvalid)) {
        [self reportStartFailureForManager:manager completion:completion];
        return;
    }
    if (status == NEVPNStatusInvalid || (!expected && status == NEVPNStatusConnected && attempt >= 40)) {
        completion(NO, @"Trạng thái TUN không hợp lệ.");
        return;
    }
    if (attempt >= 40) {
        completion(NO, expected ? @"TUN khởi động quá thời gian chờ." : @"TUN dừng quá thời gian chờ.");
        return;
    }
    dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)(250 * NSEC_PER_MSEC)), dispatch_get_main_queue(), ^{
        [self waitForManager:manager connected:expected attempt:attempt + 1 completion:completion];
    });
}

+ (void)reportStartFailureForManager:(NETunnelProviderManager *)manager completion:(void (^)(BOOL, NSString * _Nullable))completion {
    void (^finish)(NSError *) = ^(NSError *error) {
        NSString *message = error.localizedDescription;
        NSString *providerLog = [self diagnosticLog];
        NSString *lastLine = [[providerLog componentsSeparatedByCharactersInSet:NSCharacterSet.newlineCharacterSet] filteredArrayUsingPredicate:[NSPredicate predicateWithBlock:^BOOL(NSString *line, NSDictionary *bindings) { (void)bindings; return line.length > 0; }]].lastObject;
        if (lastLine.length) message = message.length ? [NSString stringWithFormat:@"%@ — %@", message, lastLine] : lastLine;
        completion(NO, message.length ? message : @"Packet Tunnel Provider đã dừng trước khi kết nối.");
    };
    if (@available(iOS 16.0, *)) {
        [manager.connection fetchLastDisconnectErrorWithCompletionHandler:^(NSError *error) { finish(error); }];
    } else {
        finish(nil);
    }
}

+ (NSString *)diagnosticLog {
    NSData *data = [NSData dataWithContentsOfFile:H2TunnelLogPath];
    if (!data.length) return @"";
    const NSUInteger maximumBytes = 8192;
    if (data.length > maximumBytes) data = [data subdataWithRange:NSMakeRange(data.length - maximumBytes, maximumBytes)];
    return [[NSString alloc] initWithData:data encoding:NSUTF8StringEncoding] ?: @"";
}

+ (void)clearDiagnosticLog {
    [[NSFileManager defaultManager] removeItemAtPath:H2TunnelLogPath error:nil];
}

+ (void)statusWithCompletion:(void (^)(BOOL, BOOL, NSString * _Nullable))completion {
    [self loadManager:^(NETunnelProviderManager *manager, NSError *error) {
        if (error) { completion(NO, NO, error.localizedDescription); return; }
        NEVPNStatus status = manager ? manager.connection.status : NEVPNStatusInvalid;
        BOOL connected = status == NEVPNStatusConnected;
        BOOL transitioning = status == NEVPNStatusConnecting || status == NEVPNStatusReasserting || status == NEVPNStatusDisconnecting;
        completion(connected, transitioning, nil);
    }];
}

@end
