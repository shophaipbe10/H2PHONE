#import "H2AgentCredentials.h"

static NSString * const CredentialsPath = @"/var/mobile/Library/Preferences/com.h2phone.remote.plist";

static NSString *UUIDHex(void) {
    NSString *uuid = [[[NSUUID UUID] UUIDString] lowercaseString];
    return [uuid stringByReplacingOccurrencesOfString:@"-" withString:@""];
}

static NSDictionary<NSString *, NSString *> *CreateCredentials(void) {
    NSDictionary *credentials = @{
        @"schema": @"1",
        @"deviceId": UUIDHex(),
    };
    [credentials writeToFile:CredentialsPath atomically:YES];
    [NSFileManager.defaultManager setAttributes:@{ NSFilePosixPermissions: @0600, NSFileOwnerAccountID: @501 }
                                   ofItemAtPath:CredentialsPath error:nil];
    return credentials;
}

@implementation H2AgentCredentials

+ (NSDictionary<NSString *,NSString *> *)current {
    @synchronized (self) {
        NSDictionary *stored = [NSDictionary dictionaryWithContentsOfFile:CredentialsPath];
        NSString *deviceID = stored[@"deviceId"];
        if ([deviceID isKindOfClass:NSString.class] && deviceID.length == 32) return stored;
        return CreateCredentials();
    }
}

+ (NSDictionary<NSString *,NSString *> *)reset {
    @synchronized (self) { return CreateCredentials(); }
}

@end
