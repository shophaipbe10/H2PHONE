#import "H2ConfigManager.h"
#import <notify.h>
#import <string.h>
#import <CoreFoundation/CoreFoundation.h>
#import <math.h>

NSString * const ConfigChangedNotification = @"com.h2phone.config.changed";
NSString * const LegacyDevBundleID = @"com.h2phone.dev";
NSString * const SafariBundleID = @"com.apple.mobilesafari";
static NSString * const ConfigPath = @"/var/mobile/Library/Preferences/com.h2phone.config.plist";
static NSString * const LegacyConfigPath = @"/var/mobile/Library/Preferences/com.h2changer.config.plist";
static NSString * const LogPath = @"/var/mobile/Library/Preferences/com.h2phone.debug.log";
static NSString * const LegacyLogPath = @"/var/mobile/Library/Preferences/com.h2changer.debug.log";
static uint64_t const RuntimeMagic = 0x4832434900000000ULL;
static uint64_t const RuntimeProfileMagic = 0x4832000000000000ULL;
static NSString * const RuntimeProfileHeaderName = @"com.h2phone.runtime.profile.header";
static NSUInteger const RuntimeProfileMaximumBytes = 32767;

@interface H2ConfigManager ()
@property (nonatomic, strong) NSMutableDictionary<NSString *, NSNumber *> *runtimeTokens;
@property (nonatomic, strong, nullable) NSDictionary<NSString *, id> *cachedRuntimeProfile;
@property (nonatomic, strong) NSMutableSet<NSString *> *loggedProfileIssues;
@property (nonatomic) uint64_t cachedRuntimeProfileHeader;
- (int)runtimeTokenForName:(NSString *)name;
- (BOOL)publishRuntimeProfile:(NSDictionary<NSString *, id> *)profile error:(NSError **)error;
- (nullable NSDictionary<NSString *, id> *)runtimeProfile;
- (void)logProfileValidationIssue:(NSString *)issue context:(NSString *)context;
@end

static NSArray<NSString *> *NormalizedApps(id apps) {
    if (![apps isKindOfClass:NSArray.class]) apps = @[];
    NSMutableArray<NSString *> *result = [NSMutableArray array];
    for (id bundleID in apps) {
        if (![bundleID isKindOfClass:NSString.class] || [bundleID length] == 0) continue;
        if ([bundleID isEqualToString:@"com.h2phone.devicetest"] || [bundleID isEqualToString:LegacyDevBundleID]) continue;
        if (![result containsObject:bundleID]) [result addObject:bundleID];
    }
    return result;
}

static BOOL ConfigEnabled(id value) {
    return [value isKindOfClass:NSNumber.class] && [value boolValue];
}

static NSString *GeneratedProfileValidationIssue(id value) {
    if (![value isKindOfClass:NSDictionary.class]) return @"generatedProfile must be an NSDictionary";
    NSDictionary *profile = value;
    for (NSString *key in @[@"name", @"model", @"board", @"ios", @"build", @"darwin"]) {
        id item = profile[key];
        if (![item isKindOfClass:NSString.class] || [item length] == 0) {
            return [NSString stringWithFormat:@"generatedProfile.%@ must be a non-empty NSString", key];
        }
        if ([key isEqualToString:@"ios"]) {
            NSArray<NSString *> *parts = [item componentsSeparatedByString:@"."];
            NSCharacterSet *nonDigits = [[NSCharacterSet characterSetWithCharactersInString:@"0123456789"] invertedSet];
            if (parts.count < 2 || parts.count > 3) return @"generatedProfile.ios has an invalid version format";
            for (NSString *part in parts) {
                if (part.length == 0 || part.length > 3 || [part rangeOfCharacterFromSet:nonDigits].location != NSNotFound) {
                    return @"generatedProfile.ios has an invalid version format";
                }
            }
        }
    }
    NSArray<NSString *> *optionalStrings = @[@"modelNumber", @"uuid", @"idfa", @"imei", @"imei2", @"ssid", @"bssid", @"carrier", @"mcc", @"mnc", @"country", @"locale", @"preferredLanguage", @"timeZone", @"webglVendor", @"webglRenderer"];
    for (NSString *key in optionalStrings) {
        id item = profile[key];
        if (item && ![item isKindOfClass:NSString.class]) {
            return [NSString stringWithFormat:@"generatedProfile.%@ must be an NSString", key];
        }
        if (([key isEqualToString:@"webglVendor"] || [key isEqualToString:@"webglRenderer"]) && [item length] > 128) {
            return [NSString stringWithFormat:@"generatedProfile.%@ exceeds the 128-character limit", key];
        }
    }

    NSArray<NSString *> *requiredNumbers = @[@"memory", @"cores", @"screenWidth", @"screenHeight", @"screenScale"];
    NSArray<NSString *> *optionalNumbers = @[@"diskTotal", @"diskFree", @"uptime", @"nativeWidth", @"nativeHeight", @"maxTouchPoints", @"latitude", @"longitude", @"battery"];
    for (NSString *key in [requiredNumbers arrayByAddingObjectsFromArray:optionalNumbers]) {
        id item = profile[key];
        if (!item && [requiredNumbers containsObject:key]) {
            return [NSString stringWithFormat:@"generatedProfile.%@ is missing; expected NSNumber", key];
        }
        if (!item) continue;
        if (![item isKindOfClass:NSNumber.class] || CFGetTypeID((__bridge CFTypeRef)item) == CFBooleanGetTypeID()) {
            return [NSString stringWithFormat:@"generatedProfile.%@ must be an NSNumber (not Boolean)", key];
        }
        double number = [item doubleValue];
        if (!isfinite(number)) return [NSString stringWithFormat:@"generatedProfile.%@ must be finite", key];
        if ([requiredNumbers containsObject:key] && number <= 0) {
            return [NSString stringWithFormat:@"generatedProfile.%@ must be greater than zero", key];
        }
        if (([key isEqualToString:@"cores"] || [key isEqualToString:@"screenWidth"] ||
             [key isEqualToString:@"screenHeight"] || [key isEqualToString:@"memory"] || [key isEqualToString:@"maxTouchPoints"] ||
             [key isEqualToString:@"nativeWidth"] || [key isEqualToString:@"nativeHeight"] ||
             [key isEqualToString:@"diskTotal"] || [key isEqualToString:@"diskFree"]) &&
            floor(number) != number) return [NSString stringWithFormat:@"generatedProfile.%@ must be an integer", key];
        if ([key isEqualToString:@"battery"] && (number < 0 || number > 1)) return @"generatedProfile.battery must be between 0 and 1";
        if ([key isEqualToString:@"latitude"] && (number < -90 || number > 90)) return @"generatedProfile.latitude must be between -90 and 90";
        if ([key isEqualToString:@"longitude"] && (number < -180 || number > 180)) return @"generatedProfile.longitude must be between -180 and 180";
        if (([key isEqualToString:@"uptime"] || [key isEqualToString:@"diskTotal"] ||
             [key isEqualToString:@"diskFree"]) && number < 0) return [NSString stringWithFormat:@"generatedProfile.%@ cannot be negative", key];
        if ([key isEqualToString:@"memory"] && number > 1000000000000.0) return @"generatedProfile.memory is outside the supported range";
        if (([key isEqualToString:@"nativeWidth"] || [key isEqualToString:@"nativeHeight"]) && (number <= 0 || number > 8192)) {
            return [NSString stringWithFormat:@"generatedProfile.%@ is outside the supported range", key];
        }
        if ([key isEqualToString:@"screenScale"] && (number < 1 || number > 4)) return @"generatedProfile.screenScale must be between 1 and 4";
        if (([key isEqualToString:@"screenWidth"] || [key isEqualToString:@"screenHeight"]) && number > 8192) {
            return [NSString stringWithFormat:@"generatedProfile.%@ exceeds 8192", key];
        }
        if ([key isEqualToString:@"cores"] && number > 32) return @"generatedProfile.cores exceeds 32";
        if ([key isEqualToString:@"maxTouchPoints"] && (number < 1 || number > 20)) return @"generatedProfile.maxTouchPoints must be between 1 and 20";
        if (([key isEqualToString:@"diskTotal"] || [key isEqualToString:@"diskFree"]) && number > 10000000000000000.0) {
            return [NSString stringWithFormat:@"generatedProfile.%@ is outside the supported range", key];
        }
        if ([key isEqualToString:@"uptime"] && number > 315360000.0) return @"generatedProfile.uptime is outside the supported range";
    }
    if (![NSPropertyListSerialization propertyList:profile isValidForFormat:NSPropertyListBinaryFormat_v1_0]) {
        return @"generatedProfile is not a valid property list";
    }
    return nil;
}

static uint32_t ProfileChecksum(NSData *data) {
    const uint8_t *bytes = data.bytes;
    uint32_t value = 2166136261u;
    for (NSUInteger index = 0; index < data.length; index++) {
        value ^= bytes[index];
        value *= 16777619u;
    }
    return value;
}

static void SetRuntimeError(NSError **error, NSInteger code, NSString *message) {
    if (error) *error = [NSError errorWithDomain:@"Config" code:code userInfo:@{NSLocalizedDescriptionKey: message}];
}

@implementation H2ConfigManager

+ (NSArray<NSDictionary<NSString *, id> *> *)profiles {
    static NSArray<NSDictionary<NSString *, id> *> *profiles;
    static dispatch_once_t onceToken;
    dispatch_once(&onceToken, ^{ profiles = @[
        @{ @"name": @"iPhone 13 Pro Max", @"model": @"iPhone14,3", @"board": @"D64AP", @"ios": @"17.7", @"build": @"21H16", @"darwin": @"23.6.0", @"uuid": @"9B625883-76C1-47D2-9D80-2EB2A397A134", @"idfa": @"74CB69A9-1D45-4AAB-8A44-013A42E479B2", @"imei": @"990000000000010", @"imei2": @"990000000000028", @"memory": @6442450944ULL, @"cores": @6, @"diskTotal": @274877906944ULL, @"diskFree": @206158430208ULL, @"uptime": @345600.0, @"ssid": @"H2-WiFi", @"bssid": @"02:64:14:03:17:07", @"screenWidth": @428, @"screenHeight": @926, @"nativeWidth": @1284, @"nativeHeight": @2778, @"screenScale": @3, @"maxTouchPoints": @5, @"carrier": @"Viettel", @"mcc": @"452", @"mnc": @"04", @"country": @"vn", @"latitude": @21.0285, @"longitude": @105.8542, @"battery": @0.85, @"webglVendor": @"Apple Inc.", @"webglRenderer": @"Apple GPU" },
        @{ @"name": @"iPhone 14 Pro Max", @"model": @"iPhone15,3", @"board": @"D74AP", @"ios": @"17.6", @"build": @"21G80", @"darwin": @"23.6.0", @"uuid": @"B91D7391-E48A-47D4-A217-6A99A7E7C0B2", @"idfa": @"0B8CE521-D67F-43E9-9CE1-91EAA4101C47", @"imei": @"990000000000036", @"imei2": @"990000000000044", @"memory": @6442450944ULL, @"cores": @6, @"diskTotal": @274877906944ULL, @"diskFree": @197568495616ULL, @"uptime": @432000.0, @"ssid": @"H2-WiFi", @"bssid": @"02:74:15:03:17:06", @"screenWidth": @430, @"screenHeight": @932, @"nativeWidth": @1290, @"nativeHeight": @2796, @"screenScale": @3, @"maxTouchPoints": @5, @"carrier": @"Viettel", @"mcc": @"452", @"mnc": @"04", @"country": @"vn", @"latitude": @21.0285, @"longitude": @105.8542, @"battery": @0.85, @"webglVendor": @"Apple Inc.", @"webglRenderer": @"Apple GPU" },
        @{ @"name": @"iPhone 15 Pro Max", @"model": @"iPhone16,2", @"board": @"D84AP", @"ios": @"18.0", @"build": @"22A3354", @"darwin": @"24.0.0", @"uuid": @"A729AE2B-9B2A-4DBF-8E45-4ACCC1F17608", @"idfa": @"D6BA9728-0FD5-42F3-AD91-381C56DC5F80", @"imei": @"990000000000051", @"imei2": @"990000000000069", @"memory": @8589934592ULL, @"cores": @6, @"diskTotal": @549755813888ULL, @"diskFree": @412316860416ULL, @"uptime": @518400.0, @"ssid": @"H2-WiFi", @"bssid": @"02:84:16:02:18:00", @"screenWidth": @430, @"screenHeight": @932, @"nativeWidth": @1290, @"nativeHeight": @2796, @"screenScale": @3, @"maxTouchPoints": @5, @"carrier": @"Viettel", @"mcc": @"452", @"mnc": @"04", @"country": @"vn", @"latitude": @21.0285, @"longitude": @105.8542, @"battery": @0.85, @"webglVendor": @"Apple Inc.", @"webglRenderer": @"Apple GPU" },
        @{ @"name": @"iPhone 16 Pro Max", @"model": @"iPhone17,2", @"board": @"D94AP", @"ios": @"18.1", @"build": @"22B83", @"darwin": @"24.1.0", @"uuid": @"85E8AB49-0F63-4E66-A854-C95126E85E1D", @"idfa": @"E75DA473-C9B4-4863-9F0B-6D96944AFC31", @"imei": @"990000000000077", @"imei2": @"990000000000085", @"memory": @8589934592ULL, @"cores": @6, @"diskTotal": @549755813888ULL, @"diskFree": @395136991232ULL, @"uptime": @604800.0, @"ssid": @"H2-WiFi", @"bssid": @"02:94:17:02:18:01", @"screenWidth": @440, @"screenHeight": @956, @"nativeWidth": @1320, @"nativeHeight": @2868, @"screenScale": @3, @"maxTouchPoints": @5, @"carrier": @"Viettel", @"mcc": @"452", @"mnc": @"04", @"country": @"vn", @"latitude": @21.0285, @"longitude": @105.8542, @"battery": @0.85, @"webglVendor": @"Apple Inc.", @"webglRenderer": @"Apple GPU" }
    ]; });
    return profiles;
}

+ (NSDictionary<NSString *, id> *)profileNamed:(NSString *)name {
    for (NSDictionary *profile in [self profiles]) if ([profile[@"name"] isEqualToString:name]) return profile;
    return [self profiles][0];
}

+ (instancetype)sharedManager {
    static H2ConfigManager *manager;
    static dispatch_once_t onceToken;
    dispatch_once(&onceToken, ^{ manager = [H2ConfigManager new]; });
    return manager;
}

- (NSDictionary<NSString *, id> *)snapshot {
    NSDictionary *value = [NSDictionary dictionaryWithContentsOfFile:ConfigPath];
    if (![value isKindOfClass:NSDictionary.class]) value = [NSDictionary dictionaryWithContentsOfFile:LegacyConfigPath];
    if ([value isKindOfClass:NSDictionary.class] && [value[@"schema"] isEqual:@2]) {
        id profileValue = value[@"generatedProfile"];
        NSString *issue = GeneratedProfileValidationIssue(profileValue);
        if (!issue) {
            NSDictionary *generatedProfile = profileValue;
            return @{ @"schema": @2, @"enabled": @(ConfigEnabled(value[@"enabled"])), @"profile": generatedProfile[@"name"], @"generatedProfile": generatedProfile, @"enabledApps": NormalizedApps(value[@"enabledApps"]) };
        }
        [self logProfileValidationIssue:issue context:@"stored config"];
    }
    if ([value isKindOfClass:NSDictionary.class] && [value[@"schema"] isEqual:@1]) {
        NSDictionary *generatedProfile = [H2ConfigManager profileNamed:value[@"profile"]];
        return @{ @"schema": @2, @"enabled": @(ConfigEnabled(value[@"enabled"])), @"profile": generatedProfile[@"name"], @"generatedProfile": generatedProfile, @"enabledApps": NormalizedApps(value[@"enabledApps"]) };
    }
    NSDictionary *generatedProfile = [H2ConfigManager profiles][0];
    return @{ @"schema": @2, @"enabled": @(NO), @"profile": generatedProfile[@"name"], @"generatedProfile": generatedProfile, @"enabledApps": @[] };
}

- (void)logProfileValidationIssue:(NSString *)issue context:(NSString *)context {
    if (issue.length == 0) return;
    NSString *entry = [NSString stringWithFormat:@"%@: %@", context, issue];
    @synchronized (self) {
        if (!self.loggedProfileIssues) self.loggedProfileIssues = [NSMutableSet set];
        if ([self.loggedProfileIssues containsObject:entry]) return;
        [self.loggedProfileIssues addObject:entry];
    }
    [self appendLog:[@"Profile validation error: " stringByAppendingString:entry]];
}

- (BOOL)saveEnabled:(BOOL)enabled profile:(NSString *)profile error:(NSError **)error {
    if (![[H2ConfigManager profileNamed:profile][@"name"] isEqualToString:profile]) {
        if (error) *error = [NSError errorWithDomain:@"Config" code:1 userInfo:@{NSLocalizedDescriptionKey: @"Unknown profile"}];
        return NO;
    }
    NSDictionary *generatedProfile = [H2ConfigManager profileNamed:profile];
    NSDictionary *value = @{ @"schema": @2, @"enabled": @(enabled), @"profile": profile, @"generatedProfile": generatedProfile, @"enabledApps": [self snapshot][@"enabledApps"] };
    NSData *data = [NSPropertyListSerialization dataWithPropertyList:value format:NSPropertyListBinaryFormat_v1_0 options:0 error:error];
    if (!data || ![data writeToFile:ConfigPath options:NSDataWritingAtomic error:error]) return NO;
    notify_post(ConfigChangedNotification.UTF8String);
    [self publishRuntimeState];
    [self appendLog:[NSString stringWithFormat:@"Config: %@ / %@", enabled ? @"ON" : @"OFF", profile]];
    return YES;
}

- (BOOL)activateGeneratedProfile:(NSDictionary<NSString *, id> *)profile enabledApps:(NSArray<NSString *> *)enabledApps error:(NSError **)error {
    NSString *issue = GeneratedProfileValidationIssue(profile);
    if (issue) {
        [self logProfileValidationIssue:issue context:@"activation"];
        if (error) *error = [NSError errorWithDomain:@"Config" code:3 userInfo:@{NSLocalizedDescriptionKey: [@"Generated device profile rejected: " stringByAppendingString:issue]}];
        return NO;
    }
    NSArray *previousApps = [self snapshot][@"enabledApps"];
    NSArray *apps = NormalizedApps(enabledApps);
    NSDictionary *value = @{ @"schema": @2, @"enabled": @(YES), @"profile": profile[@"name"], @"generatedProfile": profile, @"enabledApps": apps };
    NSData *data = [NSPropertyListSerialization dataWithPropertyList:value format:NSPropertyListBinaryFormat_v1_0 options:0 error:error];
    if (!data || ![data writeToFile:ConfigPath options:NSDataWritingAtomic error:error]) return NO;
    notify_post(ConfigChangedNotification.UTF8String);
    if (![self publishRuntimeProfile:profile error:error]) return NO;
    NSMutableSet<NSString *> *unionSet = [NSMutableSet setWithArray:previousApps];
    [unionSet addObjectsFromArray:apps];
    for (NSString *bundleID in unionSet) [self publishRuntimeStateForBundleID:bundleID];
    [self appendLog:[NSString stringWithFormat:@"Generated profile activated: %@ / %@", profile[@"name"], profile[@"model"]]];
    [self appendLog:[NSString stringWithFormat:@"Profile diagnostics: original=NO, device UUID=%@, Keychain namespace=h2phone.%@.", profile[@"uuid"], [profile[@"uuid"] lowercaseString]]];
    return YES;
}

- (BOOL)restoreOriginal:(NSError **)error {
    NSDictionary *current = [self snapshot];
    NSDictionary *value = @{ @"schema": @2, @"enabled": @(NO), @"profile": current[@"profile"], @"generatedProfile": current[@"generatedProfile"], @"enabledApps": current[@"enabledApps"] };
    NSData *data = [NSPropertyListSerialization dataWithPropertyList:value format:NSPropertyListBinaryFormat_v1_0 options:0 error:error];
    if (!data || ![data writeToFile:ConfigPath options:NSDataWritingAtomic error:error]) return NO;
    notify_post(ConfigChangedNotification.UTF8String);
    [self publishRuntimeState];
    [self appendLog:@"Config: OFF / restore original"];
    [self appendLog:@"Profile diagnostics: original=YES, Keychain namespace=original (unscoped); actual slot is recorded by the profile operation"];
    return YES;
}

- (BOOL)setAppEnabled:(BOOL)enabled bundleID:(NSString *)bundleID error:(NSError **)error {
    @synchronized (self) {
    if (bundleID.length == 0 || ([bundleID hasPrefix:@"com.apple."] && ![bundleID isEqualToString:SafariBundleID]) || [bundleID isEqualToString:@"com.h2phone.app"]) {
        if (error) *error = [NSError errorWithDomain:@"Config" code:2 userInfo:@{NSLocalizedDescriptionKey: @"This app cannot be selected."}];
        return NO;
    }
    NSDictionary *current = [self snapshot];
    NSMutableOrderedSet *apps = [NSMutableOrderedSet orderedSetWithArray:current[@"enabledApps"]];
    if (enabled) [apps addObject:bundleID]; else [apps removeObject:bundleID];
    NSDictionary *value = @{ @"schema": @2, @"enabled": current[@"enabled"], @"profile": current[@"profile"], @"generatedProfile": current[@"generatedProfile"], @"enabledApps": apps.array };
    NSData *data = [NSPropertyListSerialization dataWithPropertyList:value format:NSPropertyListBinaryFormat_v1_0 options:0 error:error];
    if (!data || ![data writeToFile:ConfigPath options:NSDataWritingAtomic error:error]) return NO;
    notify_post(ConfigChangedNotification.UTF8String);
    [self publishRuntimeState];
    [self publishRuntimeStateForBundleID:bundleID];
    [self appendLog:[NSString stringWithFormat:@"App %@: %@", enabled ? @"enabled" : @"disabled", bundleID]];
    return YES;
    }
}

- (BOOL)isFakeActiveForBundleID:(NSString *)bundleID {
    if (bundleID.length == 0 || ([bundleID hasPrefix:@"com.apple."] && ![bundleID isEqualToString:SafariBundleID]) || [bundleID isEqualToString:@"com.h2phone.app"]) return NO;
    return [[self effectiveConfigForBundleID:bundleID][@"enabled"] boolValue];
}

- (NSString *)runtimeNameForBundleID:(NSString *)bundleID {
    return [@"com.h2phone.runtime." stringByAppendingString:bundleID];
}

- (int)runtimeTokenForBundleID:(NSString *)bundleID {
    return [self runtimeTokenForName:[self runtimeNameForBundleID:bundleID]];
}

- (int)runtimeTokenForName:(NSString *)name {
    @synchronized (self) {
        if (!self.runtimeTokens) self.runtimeTokens = [NSMutableDictionary dictionary];
        NSNumber *cached = self.runtimeTokens[name];
        if (cached) return cached.intValue;
        int token = -1;
        if (notify_register_check(name.UTF8String, &token) != 0) return -1;
        self.runtimeTokens[name] = @(token);
        return token;
    }
}

- (NSString *)runtimeProfileChunkName:(NSUInteger)index bank:(NSUInteger)bank {
    return [NSString stringWithFormat:@"com.h2phone.runtime.profile.%lu.chunk.%lu", (unsigned long)bank, (unsigned long)index];
}

- (BOOL)publishRuntimeProfile:(NSDictionary<NSString *, id> *)profile error:(NSError **)error {
    NSString *issue = GeneratedProfileValidationIssue(profile);
    if (issue) {
        [self logProfileValidationIssue:issue context:@"runtime publish"];
        SetRuntimeError(error, 4, [@"Generated profile rejected: " stringByAppendingString:issue]);
        return NO;
    }
    NSData *data = [NSPropertyListSerialization dataWithPropertyList:profile format:NSPropertyListBinaryFormat_v1_0 options:0 error:error];
    if (!data) return NO;
    if (data.length == 0 || data.length > RuntimeProfileMaximumBytes) {
        SetRuntimeError(error, 4, @"Generated profile is too large for runtime delivery.");
        return NO;
    }

    int headerToken = [self runtimeTokenForName:RuntimeProfileHeaderName];
    if (headerToken < 0) {
        SetRuntimeError(error, 5, @"Runtime profile channel is unavailable.");
        return NO;
    }
    uint64_t currentHeader = 0;
    notify_get_state(headerToken, &currentHeader);
    NSUInteger runtimeProfileBank = (currentHeader & 0xffff000000000000ULL) == RuntimeProfileMagic
        ? (((currentHeader >> 47) & 1) ^ 1)
        : 0;

    const uint8_t *bytes = data.bytes;
    NSUInteger chunkCount = (data.length + sizeof(uint64_t) - 1) / sizeof(uint64_t);
    for (NSUInteger index = 0; index < chunkCount; index++) {
        uint64_t chunk = 0;
        NSUInteger offset = index * sizeof(uint64_t);
        NSUInteger count = MIN(sizeof(uint64_t), data.length - offset);
        memcpy(&chunk, bytes + offset, count);
        int token = [self runtimeTokenForName:[self runtimeProfileChunkName:index bank:runtimeProfileBank]];
        if (token < 0 || notify_set_state(token, chunk) != 0) {
            SetRuntimeError(error, 6, @"Runtime profile data could not be published.");
            return NO;
        }
    }

    uint64_t header = RuntimeProfileMagic | ((uint64_t)runtimeProfileBank << 47) | ((uint64_t)data.length << 32) | ProfileChecksum(data);
    if (notify_set_state(headerToken, header) != 0) {
        SetRuntimeError(error, 7, @"Runtime profile activation could not be published.");
        return NO;
    }
    notify_post(RuntimeProfileHeaderName.UTF8String);
    @synchronized (self) {
        self.cachedRuntimeProfile = profile;
        self.cachedRuntimeProfileHeader = header;
    }
    return YES;
}

- (NSDictionary<NSString *, id> *)runtimeProfile {
    int headerToken = [self runtimeTokenForName:RuntimeProfileHeaderName];
    uint64_t header = 0;
    if (headerToken < 0 || notify_get_state(headerToken, &header) != 0 || (header & 0xffff000000000000ULL) != RuntimeProfileMagic) return nil;
    @synchronized (self) {
        if (self.cachedRuntimeProfile && self.cachedRuntimeProfileHeader == header) return self.cachedRuntimeProfile;
    }

    NSUInteger runtimeProfileBank = (NSUInteger)((header >> 47) & 1);
    NSUInteger length = (NSUInteger)((header >> 32) & 0x7fff);
    if (length == 0 || length > RuntimeProfileMaximumBytes) return nil;
    NSMutableData *data = [NSMutableData dataWithLength:length];
    uint8_t *bytes = data.mutableBytes;
    NSUInteger chunkCount = (length + sizeof(uint64_t) - 1) / sizeof(uint64_t);
    for (NSUInteger index = 0; index < chunkCount; index++) {
        uint64_t chunk = 0;
        int token = [self runtimeTokenForName:[self runtimeProfileChunkName:index bank:runtimeProfileBank]];
        if (token < 0 || notify_get_state(token, &chunk) != 0) return nil;
        NSUInteger offset = index * sizeof(uint64_t);
        memcpy(bytes + offset, &chunk, MIN(sizeof(uint64_t), length - offset));
    }
    if (ProfileChecksum(data) != (uint32_t)header) {
        [self logProfileValidationIssue:@"runtime profile checksum mismatch" context:@"runtime delivery"];
        return nil;
    }
    NSDictionary *profile = [NSPropertyListSerialization propertyListWithData:data options:NSPropertyListImmutable format:nil error:nil];
    NSString *issue = GeneratedProfileValidationIssue(profile);
    if (issue) {
        [self logProfileValidationIssue:issue context:@"runtime delivery"];
        return nil;
    }
    @synchronized (self) {
        self.cachedRuntimeProfile = profile;
        self.cachedRuntimeProfileHeader = header;
    }
    return profile;
}

- (void)publishRuntimeStateForBundleID:(NSString *)bundleID {
    NSDictionary *config = [self snapshot];
    int token = [self runtimeTokenForBundleID:bundleID];
    if (token < 0) return;
    BOOL active = [config[@"enabled"] boolValue] && [config[@"enabledApps"] containsObject:bundleID];
    uint64_t state = RuntimeMagic | (active ? 1 : 0);
    notify_set_state(token, state);
    notify_post([self runtimeNameForBundleID:bundleID].UTF8String);
}

- (void)publishRuntimeState {
    NSDictionary *config = [self snapshot];
    [self publishRuntimeProfile:config[@"generatedProfile"] error:nil];
    for (NSString *bundleID in config[@"enabledApps"]) [self publishRuntimeStateForBundleID:bundleID];
}

- (NSDictionary<NSString *, id> *)effectiveConfigForBundleID:(NSString *)bundleID {
    if (bundleID.length > 0) {
        int token = [self runtimeTokenForBundleID:bundleID];
        uint64_t state = 0;
        if (token >= 0 && notify_get_state(token, &state) == 0 && (state & 0xffffffff00000000ULL) == RuntimeMagic) {
            NSDictionary *profile = [self runtimeProfile];
            NSDictionary *safeProfile = profile ?: [H2ConfigManager profiles][0];
            return @{ @"enabled": @(((state & 1) != 0) && profile != nil), @"profile": safeProfile[@"name"], @"generatedProfile": safeProfile };
        }
    }
    NSDictionary *fallback = [self snapshot];
    if (bundleID.length == 0) return @{ @"enabled": @(NO), @"profile": fallback[@"profile"], @"generatedProfile": fallback[@"generatedProfile"] };
    BOOL active = [fallback[@"enabled"] boolValue] && [fallback[@"enabledApps"] containsObject:bundleID];
    return @{ @"enabled": @(active), @"profile": fallback[@"profile"], @"generatedProfile": fallback[@"generatedProfile"] };
}

- (void)appendLog:(NSString *)message {
    @synchronized (self) {
        NSString *line = [NSString stringWithFormat:@"%@ %@\n", [NSDate date], message];
        NSFileHandle *handle = [NSFileHandle fileHandleForWritingAtPath:LogPath];
        if (!handle) {
            [line writeToFile:LogPath atomically:YES encoding:NSUTF8StringEncoding error:nil];
            return;
        }
        @try {
            [handle seekToEndOfFile];
            [handle writeData:[line dataUsingEncoding:NSUTF8StringEncoding]];
            [handle closeFile];
        } @catch (NSException *exception) { [handle closeFile]; }
    }
}

- (NSArray<NSString *> *)recentLogs {
    NSString *content = [NSString stringWithContentsOfFile:LogPath encoding:NSUTF8StringEncoding error:nil];
    if (!content) content = [NSString stringWithContentsOfFile:LegacyLogPath encoding:NSUTF8StringEncoding error:nil];
    content = content ?: @"";
    NSArray *lines = [content componentsSeparatedByString:@"\n"];
    NSUInteger start = lines.count > 100 ? lines.count - 100 : 0;
    return [lines subarrayWithRange:NSMakeRange(start, lines.count - start)];
}
@end
