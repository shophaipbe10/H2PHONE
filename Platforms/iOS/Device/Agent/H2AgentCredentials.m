#import "H2AgentCredentials.h"
#import <Security/Security.h>
#import <stdlib.h>

static NSString * const CredentialsPath = @"/var/mobile/Library/Preferences/com.h2phone.remote.plist";

static NSString *UUIDHex(void) {
    NSString *uuid = [[[NSUUID UUID] UUIDString] lowercaseString];
    return [uuid stringByReplacingOccurrencesOfString:@"-" withString:@""];
}

static NSString *RandomHex(NSUInteger byteCount) {
    NSMutableData *data = [NSMutableData dataWithLength:byteCount];
    if (SecRandomCopyBytes(kSecRandomDefault, byteCount, data.mutableBytes) != errSecSuccess) {
        NSMutableString *fallback = [NSMutableString stringWithCapacity:byteCount * 2];
        while (fallback.length < byteCount * 2) [fallback appendString:UUIDHex()];
        return [fallback substringToIndex:byteCount * 2];
    }
    const uint8_t *bytes = data.bytes;
    NSMutableString *result = [NSMutableString stringWithCapacity:byteCount * 2];
    for (NSUInteger index = 0; index < byteCount; index++) [result appendFormat:@"%02x", bytes[index]];
    return result;
}

static NSDictionary<NSString *, NSString *> *CreateCredentials(void) {
    uint32_t value = 0;
    if (SecRandomCopyBytes(kSecRandomDefault, sizeof(value), (uint8_t *)&value) != errSecSuccess) {
        value = arc4random_uniform(1000000);
    }
    NSDictionary *credentials = @{
        @"schema": @"1",
        @"deviceId": UUIDHex(),
        @"token": RandomHex(32),
        @"pairingCode": [NSString stringWithFormat:@"%06u", value % 1000000],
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
        NSString *token = stored[@"token"];
        NSString *code = stored[@"pairingCode"];
        NSString *deviceID = stored[@"deviceId"];
        if ([token isKindOfClass:NSString.class] && token.length == 64 &&
            [code isKindOfClass:NSString.class] && code.length == 6 &&
            [deviceID isKindOfClass:NSString.class] && deviceID.length == 32) return stored;
        return CreateCredentials();
    }
}

+ (BOOL)constantTimeString:(NSString *)left equals:(NSString *)right {
    NSData *a = [left dataUsingEncoding:NSUTF8StringEncoding] ?: NSData.data;
    NSData *b = [right dataUsingEncoding:NSUTF8StringEncoding] ?: NSData.data;
    const uint8_t *ab = a.bytes, *bb = b.bytes;
    NSUInteger count = MAX(a.length, b.length);
    uint8_t difference = (uint8_t)(a.length ^ b.length);
    for (NSUInteger index = 0; index < count; index++) {
        uint8_t av = index < a.length ? ab[index] : 0;
        uint8_t bv = index < b.length ? bb[index] : 0;
        difference |= av ^ bv;
    }
    return difference == 0;
}

+ (BOOL)tokenMatches:(NSString *)candidate {
    return [candidate isKindOfClass:NSString.class] && [self constantTimeString:candidate equals:self.current[@"token"]];
}

+ (BOOL)pairingCodeMatches:(NSString *)candidate {
    return [candidate isKindOfClass:NSString.class] && [self constantTimeString:candidate equals:self.current[@"pairingCode"]];
}

+ (NSDictionary<NSString *,NSString *> *)reset {
    @synchronized (self) { return CreateCredentials(); }
}

@end
