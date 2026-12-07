#import "H2ProxyConfigService.h"
#import <notify.h>

static NSString * const ProxyConfigPath = @"/var/mobile/Library/Preferences/com.h2phone.proxy.plist";
static NSString * const ProxyChangedNotification = @"com.h2phone.proxy.changed";

static NSDictionary *DefaultProxyConfiguration(void) {
    return @{ @"schema": @1, @"enabled": @NO, @"allApps": @NO, @"systemWiFi": @NO, @"type": @"http", @"host": @"", @"port": @0,
              @"username": @"", @"password": @"", @"bundleIDs": @[] };
}

static BOOL ProxyString(id value, NSUInteger maximumLength) {
    return [value isKindOfClass:NSString.class] && [value length] <= maximumLength;
}

@implementation H2ProxyConfigService
+ (NSDictionary<NSString *,id> *)configuration {
    NSDictionary *stored = [NSDictionary dictionaryWithContentsOfFile:ProxyConfigPath];
    return [stored isKindOfClass:NSDictionary.class] && [stored[@"schema"] isEqual:@1] ? stored : DefaultProxyConfiguration();
}

+ (BOOL)saveConfiguration:(NSDictionary<NSString *,id> *)configuration failureMessage:(NSString **)failureMessage {
    NSString *type = configuration[@"type"];
    NSNumber *port = configuration[@"port"];
    NSArray *bundleIDs = configuration[@"bundleIDs"];
    BOOL valid = [configuration[@"enabled"] isKindOfClass:NSNumber.class] && [configuration[@"allApps"] isKindOfClass:NSNumber.class] &&
        [configuration[@"systemWiFi"] isKindOfClass:NSNumber.class] &&
        ([type isEqualToString:@"http"] || [type isEqualToString:@"socks5"]) && ProxyString(configuration[@"host"], 253) &&
        ProxyString(configuration[@"username"], 256) && ProxyString(configuration[@"password"], 1024) &&
        [port isKindOfClass:NSNumber.class] && port.integerValue >= 0 && port.integerValue <= 65535 && [bundleIDs isKindOfClass:NSArray.class];
    if (!valid) { if (failureMessage) *failureMessage = @"Cấu hình proxy không hợp lệ."; return NO; }
    NSMutableOrderedSet *normalizedIDs = [NSMutableOrderedSet orderedSet];
    for (id value in bundleIDs) if (ProxyString(value, 255) && [value length] > 0) [normalizedIDs addObject:value];
    NSDictionary *stored = @{ @"schema": @1, @"enabled": configuration[@"enabled"], @"allApps": configuration[@"allApps"], @"systemWiFi": configuration[@"systemWiFi"],
        @"type": type, @"host": configuration[@"host"], @"port": port, @"username": configuration[@"username"],
        @"password": configuration[@"password"], @"bundleIDs": normalizedIDs.array };
    NSError *error = nil;
    NSData *data = [NSPropertyListSerialization dataWithPropertyList:stored format:NSPropertyListBinaryFormat_v1_0 options:0 error:&error];
    if (!data || ![data writeToFile:ProxyConfigPath options:NSDataWritingAtomic error:&error]) {
        if (failureMessage) *failureMessage = error.localizedDescription ?: @"Không thể lưu cấu hình proxy."; return NO;
    }
    [NSFileManager.defaultManager setAttributes:@{NSFilePosixPermissions:@0600} ofItemAtPath:ProxyConfigPath error:nil];
    notify_post(ProxyChangedNotification.UTF8String);
    return YES;
}
@end
