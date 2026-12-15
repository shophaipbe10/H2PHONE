#import <UIKit/UIKit.h>
#import "H2ConfigManager.h"
#import "WebFingerprint.h"
#import "KeychainProfile.h"
#import <Security/Security.h>
#import <sys/sysctl.h>
#import <sys/utsname.h>
#import <errno.h>
#import <stdio.h>
#import <stdlib.h>
#import <math.h>
#import <string.h>
#import <dlfcn.h>
#import <WebKit/WebKit.h>
#import <objc/runtime.h>
#import <AdSupport/AdSupport.h>
#import <CoreLocation/CoreLocation.h>
#import <CoreTelephony/CTCarrier.h>
#import <CoreTelephony/CTTelephonyNetworkInfo.h>
#import <CoreMotion/CoreMotion.h>
#import <SystemConfiguration/CaptiveNetwork.h>
#import <notify.h>
#import <sys/time.h>
#import <CoreFoundation/CoreFoundation.h>
#import <CFNetwork/CFNetwork.h>

FOUNDATION_EXPORT NSDictionary<NSString *, id> *ProxyDictionaryForCurrentProcess(void);

static char OriginalUserAgentKey;
static __thread BOOL SettingWebUserAgent;
static __thread BOOL ReadingConfig;
static __thread BOOL ReadingFilesystemProfile;
static NSHashTable<WKWebView *> *TrackedWebViews;
static int RuntimeNotificationToken = -1;

static NSString *StringOrEmpty(id value) {
    if ([value isKindOfClass:NSString.class]) return value;
    if ([value respondsToSelector:@selector(stringValue)]) {
        NSString *string = [value stringValue];
        if ([string isKindOfClass:NSString.class]) return string;
    }
    return @"";
}

static NSString *ProfileString(NSDictionary<NSString *, id> *profile, NSString *key) {
    id value = profile[key];
    return [value isKindOfClass:NSString.class] && [value length] > 0 ? value : nil;
}

static NSNumber *ProfileNumber(NSDictionary<NSString *, id> *profile, NSString *key) {
    id value = profile[key];
    if (![value isKindOfClass:NSNumber.class] ||
        CFGetTypeID((__bridge CFTypeRef)value) == CFBooleanGetTypeID()) return nil;
    return isfinite([value doubleValue]) ? value : nil;
}

static NSNumber *ProfileInteger(NSDictionary<NSString *, id> *profile, NSString *key, NSInteger minimum, NSInteger maximum) {
    NSNumber *value = ProfileNumber(profile, key);
    double number = value.doubleValue;
    if (!value || number < minimum || number > maximum || floor(number) != number) return nil;
    return value;
}

static NSString *ProfileOSVersion(NSDictionary<NSString *, id> *profile) {
    NSString *version = ProfileString(profile, @"ios");
    NSArray<NSString *> *parts = [version componentsSeparatedByString:@"."];
    if (!version || parts.count < 2 || parts.count > 3) return nil;
    NSCharacterSet *nonDigits = [[NSCharacterSet characterSetWithCharactersInString:@"0123456789"] invertedSet];
    for (NSString *part in parts) {
        if (part.length == 0 || part.length > 3 || [part rangeOfCharacterFromSet:nonDigits].location != NSNotFound) return nil;
    }
    return version;
}

static BOOL IsExcludedBundle(NSString *bundleID) {
    if (!bundleID.length || [bundleID isEqualToString:@"com.h2phone.app"]) return YES;
    return [bundleID hasPrefix:@"com.apple."] && ![bundleID isEqualToString:SafariBundleID];
}

static NSDictionary<NSString *, id> *CurrentConfig(void) {
    if (ReadingConfig) return nil;
    ReadingConfig = YES;
    NSDictionary *config = nil;
    @try {
        NSString *bundleID = [NSBundle mainBundle].bundleIdentifier;
        if (bundleID.length) config = [[H2ConfigManager sharedManager] effectiveConfigForBundleID:bundleID];
    } @finally {
        ReadingConfig = NO;
    }
    return [config isKindOfClass:NSDictionary.class] ? config : nil;
}

static BOOL FakeEnabled(void) {
    if (ReadingConfig) return NO;
    NSString *bundleID = [NSBundle mainBundle].bundleIdentifier;
    if (IsExcludedBundle(bundleID) || [bundleID isEqualToString:SafariBundleID]) return NO;
    return [CurrentConfig()[@"enabled"] boolValue];
}

static NSDictionary<NSString *, id> *Profile(void) {
    if (ReadingConfig) return nil;
    NSDictionary *config = CurrentConfig();
    NSDictionary *profile = config[@"generatedProfile"];
    if (![profile isKindOfClass:NSDictionary.class]) profile = [H2ConfigManager profileNamed:StringOrEmpty(config[@"profile"])];
    return [profile isKindOfClass:NSDictionary.class] ? profile : nil;
}

static NSDictionary<NSString *, id> *EnabledProfile(void) {
    if (ReadingConfig) return nil;
    NSString *bundleID = [NSBundle mainBundle].bundleIdentifier;
    if (IsExcludedBundle(bundleID) || [bundleID isEqualToString:SafariBundleID]) return nil;
    NSDictionary *config = CurrentConfig();
    if (![config[@"enabled"] boolValue]) return nil;
    NSDictionary *profile = config[@"generatedProfile"];
    if (![profile isKindOfClass:NSDictionary.class]) profile = [H2ConfigManager profileNamed:StringOrEmpty(config[@"profile"])];
    return [profile isKindOfClass:NSDictionary.class] ? profile : nil;
}

static NSDictionary<NSString *, id> *WebEnabledProfile(void) {
    if (ReadingConfig) return nil;
    NSString *bundleID = [NSBundle mainBundle].bundleIdentifier;
    if (IsExcludedBundle(bundleID)) return nil;
    NSDictionary *config = CurrentConfig();
    if (![config[@"enabled"] boolValue]) return nil;
    NSDictionary *profile = config[@"generatedProfile"];
    if (![profile isKindOfClass:NSDictionary.class]) profile = [H2ConfigManager profileNamed:StringOrEmpty(config[@"profile"])];
    return [profile isKindOfClass:NSDictionary.class] ? profile : nil;
}

static NSString *EnabledProfileIdentifier(void) {
    return ProfileString(EnabledProfile(), @"uuid");
}

%hookf(OSStatus, SecItemAdd, CFDictionaryRef attributes, CFTypeRef *result) {
    NSString *identifier = EnabledProfileIdentifier();
    return identifier ? %orig((__bridge CFDictionaryRef)KeychainQueryForProfile(attributes, identifier), result) : %orig;
}

%hookf(OSStatus, SecItemCopyMatching, CFDictionaryRef query, CFTypeRef *result) {
    NSString *identifier = EnabledProfileIdentifier();
    if (!identifier) return %orig;
    OSStatus status = %orig((__bridge CFDictionaryRef)KeychainQueryForProfile(query, identifier), result);
    if (status == errSecSuccess && result && *result) {
        id normalized = KeychainResultForProfile(*result, identifier);
        CFTypeRef replacement = CFBridgingRetain(normalized);
        CFRelease(*result);
        *result = replacement;
    }
    return status;
}

%hookf(OSStatus, SecItemUpdate, CFDictionaryRef query, CFDictionaryRef attributesToUpdate) {
    NSString *identifier = EnabledProfileIdentifier();
    return identifier ? %orig((__bridge CFDictionaryRef)KeychainQueryForProfile(query, identifier), (__bridge CFDictionaryRef)KeychainUpdateAttributesForProfile(attributesToUpdate, query, identifier)) : %orig;
}

%hookf(OSStatus, SecItemDelete, CFDictionaryRef query) {
    NSString *identifier = EnabledProfileIdentifier();
    return identifier ? %orig((__bridge CFDictionaryRef)KeychainQueryForProfile(query, identifier)) : %orig;
}

%hookf(SecKeyRef, SecKeyCreateRandomKey, CFDictionaryRef parameters, CFErrorRef *error) {
    NSString *identifier = EnabledProfileIdentifier();
    return identifier ? %orig((__bridge CFDictionaryRef)KeyCreationParametersForProfile(parameters, identifier), error) : %orig;
}

%hookf(OSStatus, SecKeyGeneratePair, CFDictionaryRef parameters, SecKeyRef *publicKey, SecKeyRef *privateKey) {
    NSString *identifier = EnabledProfileIdentifier();
    return identifier ? %orig((__bridge CFDictionaryRef)KeyCreationParametersForProfile(parameters, identifier), publicKey, privateKey) : %orig;
}

static NSString *WebUserAgentForProfile(NSDictionary<NSString *, id> *profile) {
    NSString *version = ProfileOSVersion(profile) ?: @"16.0";
    NSString *cpuVersion = [version stringByReplacingOccurrencesOfString:@"." withString:@"_"];
    return [NSString stringWithFormat:@"Mozilla/5.0 (iPhone; CPU iPhone OS %@ like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/%@ Mobile/15E148 Safari/604.1", cpuVersion, version];
}

static BOOL IsUserAgentKey(NSString *key) {
    if (![key isKindOfClass:NSString.class]) return NO;
    NSString *normalized = key.lowercaseString;
    return [normalized isEqualToString:@"useragent"] || [normalized isEqualToString:@"user-agent"];
}

static NSNumber *UnsignedNumber(id value) {
    if ([value isKindOfClass:NSNumber.class]) {
        if (CFGetTypeID((__bridge CFTypeRef)value) == CFBooleanGetTypeID()) return nil;
        double number = [value doubleValue];
        if (!isfinite(number) || number < 0 || floor(number) != number) return nil;
        return @([value unsignedLongLongValue]);
    }
    if (![value isKindOfClass:NSString.class] || [value length] == 0) return nil;
    const char *text = [value UTF8String];
    char *end = NULL;
    errno = 0;
    unsigned long long parsed = strtoull(text, &end, 10);
    if (errno != 0 || end == text || (end && *end != '\0')) return nil;
    return @(parsed);
}

static BOOL IsDirectUserAgentScript(NSString *script) {
    if (![script isKindOfClass:NSString.class]) return NO;
    NSString *normalized = [[script stringByTrimmingCharactersInSet:NSCharacterSet.whitespaceAndNewlineCharacterSet] stringByReplacingOccurrencesOfString:@";" withString:@""];
    return [normalized isEqualToString:@"navigator.userAgent"] || [normalized isEqualToString:@"window.navigator.userAgent"];
}

static NSDictionary *FakeSystemVersionDictionary(NSDictionary *original, NSDictionary<NSString *, id> *profile) {
    if (!original || !profile) return original;
    NSMutableDictionary *fake = [original mutableCopy] ?: [NSMutableDictionary dictionary];
    NSString *ios = ProfileOSVersion(profile);
    NSString *build = ProfileString(profile, @"build");
    fake[@"ProductName"] = @"iPhone OS";
    if (ios.length) fake[@"ProductVersion"] = ios;
    if (build.length) fake[@"ProductBuildVersion"] = build;
    return fake;
}

static void ApplyWebUserAgent(WKWebView *webView) {
    if (!webView) return;
    NSDictionary<NSString *, id> *profile = WebEnabledProfile();
    BOOL enabled = profile != nil;
    id original = objc_getAssociatedObject(webView, &OriginalUserAgentKey);
    if (enabled) {
        if (!original) objc_setAssociatedObject(webView, &OriginalUserAgentKey, webView.customUserAgent ?: NSNull.null, OBJC_ASSOCIATION_RETAIN_NONATOMIC);
        NSString *fake = WebUserAgentForProfile(profile);
        if (fake.length && ![webView.customUserAgent isEqualToString:fake]) {
            SettingWebUserAgent = YES;
            @try {
                webView.customUserAgent = fake;
            } @finally {
                SettingWebUserAgent = NO;
            }
        }
    } else if (original) {
        SettingWebUserAgent = YES;
        @try {
            webView.customUserAgent = original == NSNull.null ? nil : original;
        } @finally {
            SettingWebUserAgent = NO;
        }
        objc_setAssociatedObject(webView, &OriginalUserAgentKey, nil, OBJC_ASSOCIATION_RETAIN_NONATOMIC);
    }
    NSString *board = ProfileString(profile, @"board") ?: @"";
    NSUInteger seed = board.length > 1 ? [board characterAtIndex:1] : 1;
    UpdateWebFingerprint(webView, enabled ? WebUserAgentForProfile(profile) : @"", profile ?: @{}, seed, enabled);
}

static void ConfigureWebView(WKWebViewConfiguration *configuration) {
    NSDictionary<NSString *, id> *profile = WebEnabledProfile();
    NSString *board = ProfileString(profile, @"board") ?: @"";
    NSUInteger seed = board.length > 1 ? [board characterAtIndex:1] : 1;
    ConfigureWebContent(configuration, profile ? WebUserAgentForProfile(profile) : @"", profile ?: @{}, seed, profile != nil);
}

static void TrackWebView(WKWebView *webView) {
    if (!webView) return;
    @synchronized (TrackedWebViews) { [TrackedWebViews addObject:webView]; }
}

static void RefreshTrackedWebViews(void) {
    NSArray<WKWebView *> *webViews;
    @synchronized (TrackedWebViews) { webViews = TrackedWebViews.allObjects; }
    for (WKWebView *webView in webViews) ApplyWebUserAgent(webView);
}

%hook UIDevice

- (NSString *)name {
    NSDictionary *profile = EnabledProfile();
    NSString *value = ProfileString(profile, @"name");
    if (!value.length) return %orig;
    return value;
}

- (NSString *)model {
    if (!FakeEnabled()) return %orig;
    return @"iPhone";
}

- (NSString *)localizedModel {
    if (!FakeEnabled()) return %orig;
    return @"iPhone";
}

- (NSString *)systemName {
    if (!FakeEnabled()) return %orig;
    return @"iOS";
}

- (NSString *)systemVersion {
    NSDictionary *profile = EnabledProfile();
    NSString *value = ProfileOSVersion(profile);
    if (!value.length) return %orig;
    return value;
}

- (NSUUID *)identifierForVendor {
    NSUUID *original = %orig;
    NSDictionary *profile = EnabledProfile();
    NSString *uuid = ProfileString(profile, @"uuid");
    if (!uuid.length) return original;
    NSUUID *fake = [[NSUUID alloc] initWithUUIDString:uuid];
    return fake ?: original;
}

- (float)batteryLevel {
    float original = %orig;
    NSDictionary *profile = EnabledProfile();
    NSNumber *battery = ProfileNumber(profile, @"battery");
    return battery && battery.doubleValue >= 0 && battery.doubleValue <= 1 && original >= 0 ? battery.floatValue : original;
}

- (UIDeviceBatteryState)batteryState {
    UIDeviceBatteryState original = %orig;
    return FakeEnabled() && original != UIDeviceBatteryStateUnknown ? UIDeviceBatteryStateUnplugged : original;
}

%end

%hook NSDictionary
+ (instancetype)dictionaryWithContentsOfFile:(NSString *)path {
    NSDictionary *original = %orig;
    if (![path isEqualToString:@"/System/Library/CoreServices/SystemVersion.plist"]) return original;
    return FakeSystemVersionDictionary(original, EnabledProfile());
}
- (instancetype)initWithContentsOfFile:(NSString *)path {
    NSDictionary *original = %orig;
    if (![path isEqualToString:@"/System/Library/CoreServices/SystemVersion.plist"]) return original;
    return FakeSystemVersionDictionary(original, EnabledProfile());
}
%end

static __thread BOOL ReadingLocalization;
static NSString *LocalizationValue(NSString *key) {
    if (ReadingConfig || ReadingLocalization) return nil;
    ReadingLocalization = YES;
    @try {
        return ProfileString(EnabledProfile(), key);
    } @finally {
        ReadingLocalization = NO;
    }
}

static NSArray<NSString *> *ProfileLanguages(void) {
    NSString *language = LocalizationValue(@"preferredLanguage");
    return language ? @[language] : nil;
}

static NSLocale *ProfileLocale(void) {
    NSString *identifier = LocalizationValue(@"locale");
    return identifier ? [[NSLocale alloc] initWithLocaleIdentifier:identifier] : nil;
}

%hook NSLocale
+ (NSLocale *)currentLocale {
    return ProfileLocale() ?: %orig;
}
+ (NSLocale *)autoupdatingCurrentLocale {
    return ProfileLocale() ?: %orig;
}
+ (NSArray *)preferredLanguages {
    return ProfileLanguages() ?: %orig;
}
%end

%hook NSTimeZone
+ (NSTimeZone *)systemTimeZone {
    NSString *zone = LocalizationValue(@"timeZone");
    if (zone) return [NSTimeZone timeZoneWithName:zone] ?: %orig;
    return %orig;
}
+ (NSTimeZone *)defaultTimeZone {
    NSString *zone = LocalizationValue(@"timeZone");
    if (zone) return [NSTimeZone timeZoneWithName:zone] ?: %orig;
    return %orig;
}
%end

%hook NSBundle
- (NSArray *)preferredLocalizations {
    NSArray *languages = ProfileLanguages();
    if (languages && self == NSBundle.mainBundle) {
        return [NSBundle preferredLocalizationsFromArray:self.localizations forPreferences:languages];
    }
    return %orig;
}
- (id)objectForInfoDictionaryKey:(NSString *)key {
    if ([self.bundlePath isEqualToString:@"/System/Library/CoreServices/SystemVersion.bundle"]) {
        NSDictionary *profile = EnabledProfile();
        if (profile) {
            NSString *ios = ProfileOSVersion(profile);
            NSString *build = ProfileString(profile, @"build");
            if ([key isEqualToString:@"ProductVersion"] && ios.length) return ios;
            if ([key isEqualToString:@"ProductBuildVersion"] && build.length) return build;
            if ([key isEqualToString:@"ProductName"]) return @"iPhone OS";
        }
    }
    return %orig;
}
- (NSDictionary<NSString *, id> *)infoDictionary {
    NSDictionary *original = %orig;
    if (![self.bundlePath isEqualToString:@"/System/Library/CoreServices/SystemVersion.bundle"]) return original;
    return FakeSystemVersionDictionary(original, EnabledProfile());
}
%end

static NSDictionary<NSFileAttributeKey, id> *FakeFilesystemAttributes(NSDictionary<NSFileAttributeKey, id> *original, NSDictionary<NSString *, id> *profile) {
    if (!original || !profile) return original;
    NSMutableDictionary *fake = [original mutableCopy];
    if (!fake) return original;
    NSNumber *total = UnsignedNumber(profile[@"diskTotal"]);
    NSNumber *free = UnsignedNumber(profile[@"diskFree"]);
    if (total) fake[NSFileSystemSize] = total;
    if (free) fake[NSFileSystemFreeSize] = free;
    return fake;
}

static NSDictionary *FilesystemProfile(void);

%hook NSFileManager
- (NSDictionary<NSFileAttributeKey, id> *)attributesOfFileSystemForPath:(NSString *)path error:(NSError **)error {
    NSDictionary *original = %orig;
    return FakeFilesystemAttributes(original, FilesystemProfile());
}
%end

static BOOL IsVolumeCapacityKey(NSURLResourceKey key) {
    return [key isEqualToString:NSURLVolumeTotalCapacityKey] ||
        [key isEqualToString:NSURLVolumeAvailableCapacityKey] ||
        [key isEqualToString:NSURLVolumeAvailableCapacityForImportantUsageKey] ||
        [key isEqualToString:NSURLVolumeAvailableCapacityForOpportunisticUsageKey];
}

static NSNumber *VolumeCapacityValue(NSURLResourceKey key, NSDictionary *profile) {
    id value = [key isEqualToString:NSURLVolumeTotalCapacityKey] ? ProfileNumber(profile, @"diskTotal") : ProfileNumber(profile, @"diskFree");
    return UnsignedNumber(value);
}

static NSDictionary *FilesystemProfile(void) {
    if (ReadingFilesystemProfile || ReadingConfig) return nil;
    NSDictionary *profile = nil;
    ReadingFilesystemProfile = YES;
    @try {
        profile = EnabledProfile();
    } @finally {
        ReadingFilesystemProfile = NO;
    }
    return profile;
}

%hook NSURL
- (BOOL)getResourceValue:(id _Nullable *)value forKey:(NSURLResourceKey)key error:(NSError **)error {
    NSDictionary *profile = IsVolumeCapacityKey(key) ? FilesystemProfile() : nil;
    NSNumber *capacity = profile ? VolumeCapacityValue(key, profile) : nil;
    if (capacity) {
        if (value) *value = capacity;
        return YES;
    }
    return %orig;
}
- (NSDictionary<NSURLResourceKey, id> *)resourceValuesForKeys:(NSArray<NSURLResourceKey> *)keys error:(NSError **)error {
    NSDictionary *original = %orig;
    if (!original) return original;
    NSDictionary *profile = FilesystemProfile();
    if (!profile) return original;
    NSMutableDictionary *fake = [original mutableCopy];
    for (NSURLResourceKey key in keys) {
        if (!IsVolumeCapacityKey(key)) continue;
        NSNumber *capacity = VolumeCapacityValue(key, profile);
        if (capacity) fake[key] = capacity;
    }
    return fake;
}
%end

%hook NSUserDefaults
- (NSArray *)arrayForKey:(NSString *)key {
    if ([key isEqualToString:@"AppleLanguages"]) return ProfileLanguages() ?: %orig;
    return %orig;
}
- (NSArray *)stringArrayForKey:(NSString *)key {
    if ([key isEqualToString:@"AppleLanguages"]) return ProfileLanguages() ?: %orig;
    return %orig;
}
- (NSString *)stringForKey:(NSString *)key {
    if ([key isEqualToString:@"AppleLocale"]) return LocalizationValue(@"locale") ?: %orig;
    if (IsUserAgentKey(key) && FakeEnabled()) return WebUserAgentForProfile(Profile());
    return %orig;
}
- (id)objectForKey:(NSString *)key {
    if ([key isEqualToString:@"AppleLocale"]) return LocalizationValue(@"locale") ?: %orig;
    if ([key isEqualToString:@"AppleLanguages"]) return ProfileLanguages() ?: %orig;
    if (IsUserAgentKey(key) && FakeEnabled()) return WebUserAgentForProfile(Profile());
    return %orig;
}
%end

%hook NSMutableURLRequest
- (void)setValue:(NSString *)value forHTTPHeaderField:(NSString *)field {
    if (value && [field caseInsensitiveCompare:@"User-Agent"] == NSOrderedSame && FakeEnabled()) value = WebUserAgentForProfile(Profile());
    %orig(value, field);
}
- (void)addValue:(NSString *)value forHTTPHeaderField:(NSString *)field {
    if ([field caseInsensitiveCompare:@"User-Agent"] == NSOrderedSame && FakeEnabled()) return [self setValue:WebUserAgentForProfile(Profile()) forHTTPHeaderField:field];
    return %orig;
}
- (void)setAllHTTPHeaderFields:(NSDictionary<NSString *, NSString *> *)fields {
    if (!FakeEnabled()) return %orig;
    NSMutableDictionary *fake = [fields mutableCopy] ?: [NSMutableDictionary dictionary];
    fake[@"User-Agent"] = WebUserAgentForProfile(Profile());
    return %orig(fake);
}
%end

%hook UIWebView
- (NSString *)stringByEvaluatingJavaScriptFromString:(NSString *)script {
    if (IsDirectUserAgentScript(script) && FakeEnabled()) return WebUserAgentForProfile(Profile());
    return %orig;
}
- (void)loadRequest:(NSURLRequest *)request {
    if (FakeEnabled()) {
        NSMutableURLRequest *fake = [request mutableCopy];
        [fake setValue:WebUserAgentForProfile(Profile()) forHTTPHeaderField:@"User-Agent"];
        return %orig(fake);
    }
    return %orig;
}
%end

%hook ASIdentifierManager
- (NSUUID *)advertisingIdentifier {
    NSUUID *original = %orig;
    NSDictionary *profile = EnabledProfile();
    if (!profile || !original || [original.UUIDString isEqualToString:@"00000000-0000-0000-0000-000000000000"]) return original;
    NSString *idfa = ProfileString(profile, @"idfa");
    if (!idfa.length) return original;
    NSUUID *fake = [[NSUUID alloc] initWithUUIDString:idfa];
    return fake ?: original;
}
%end

%hook CLLocation
- (CLLocationCoordinate2D)coordinate {
    if (!FakeEnabled()) return %orig;
    NSDictionary *profile = Profile();
    NSNumber *latitude = ProfileNumber(profile, @"latitude");
    NSNumber *longitude = ProfileNumber(profile, @"longitude");
    if (!latitude || !longitude || latitude.doubleValue < -90 || latitude.doubleValue > 90 ||
        longitude.doubleValue < -180 || longitude.doubleValue > 180) return %orig;
    return CLLocationCoordinate2DMake(latitude.doubleValue, longitude.doubleValue);
}
- (CLLocationDistance)altitude { if (!FakeEnabled()) return %orig; return 12.0; }
- (CLLocationAccuracy)horizontalAccuracy { if (!FakeEnabled()) return %orig; return 5.0; }
- (CLLocationAccuracy)verticalAccuracy { if (!FakeEnabled()) return %orig; return 8.0; }
- (CLLocationSpeed)speed { if (!FakeEnabled()) return %orig; return 0.0; }
- (CLLocationDirection)course { if (!FakeEnabled()) return %orig; return -1.0; }
%end


%hook CTCarrier
- (NSString *)carrierName {
    NSDictionary *profile = EnabledProfile();
    NSString *value = ProfileString(profile, @"carrier");
    if (!value.length) return %orig;
    return value;
}
- (NSString *)mobileCountryCode {
    NSDictionary *profile = EnabledProfile();
    NSString *value = ProfileString(profile, @"mcc");
    if (!value.length) return %orig;
    return value;
}
- (NSString *)mobileNetworkCode {
    NSDictionary *profile = EnabledProfile();
    NSString *value = ProfileString(profile, @"mnc");
    if (!value.length) return %orig;
    return value;
}
- (NSString *)isoCountryCode {
    NSDictionary *profile = EnabledProfile();
    NSString *value = ProfileString(profile, @"country");
    if (!value.length) return %orig;
    return value;
}
%end

%hook CTTelephonyNetworkInfo
- (NSString *)currentRadioAccessTechnology {
    if (FakeEnabled()) return CTRadioAccessTechnologyLTE;
    return %orig;
}
- (NSDictionary<NSString *, NSString *> *)serviceCurrentRadioAccessTechnology {
    NSDictionary<NSString *, NSString *> *original = %orig;
    if (!FakeEnabled()) return original;
    if (!original.count) return @{ @"PrimaryService": CTRadioAccessTechnologyLTE };
    NSMutableDictionary *fake = [NSMutableDictionary dictionaryWithCapacity:original.count];
    for (id service in original) if ([service isKindOfClass:NSString.class]) fake[service] = CTRadioAccessTechnologyLTE;
    return fake.count ? fake : @{ @"PrimaryService": CTRadioAccessTechnologyLTE };
}
%end

%hook CMAccelerometerData
- (CMAcceleration)acceleration {
    if (!FakeEnabled()) return %orig;
    CMAcceleration value = { 0, 0, -1 };
    return value;
}
%end

%hook CMGyroData
- (CMRotationRate)rotationRate {
    if (!FakeEnabled()) return %orig;
    CMRotationRate value = { 0, 0, 0 };
    return value;
}
%end

%hook CMDeviceMotion
- (CMAcceleration)gravity {
    if (!FakeEnabled()) return %orig;
    CMAcceleration value = { 0, 0, -1 };
    return value;
}
- (CMAcceleration)userAcceleration {
    if (!FakeEnabled()) return %orig;
    CMAcceleration value = { 0, 0, 0 };
    return value;
}
- (CMRotationRate)rotationRate {
    if (!FakeEnabled()) return %orig;
    CMRotationRate value = { 0, 0, 0 };
    return value;
}
%end

%hook NSProcessInfo

- (NSTimeInterval)systemUptime {
    NSDictionary *profile = EnabledProfile();
    NSNumber *uptime = ProfileNumber(profile, @"uptime");
    if (!uptime || uptime.doubleValue < 0) return %orig;
    return uptime.doubleValue;
}

- (NSProcessInfoThermalState)thermalState {
    if (!FakeEnabled()) return %orig;
    return NSProcessInfoThermalStateNominal;
}

- (BOOL)isLowPowerModeEnabled {
    if (!FakeEnabled()) return %orig;
    return NO;
}

- (unsigned long long)physicalMemory {
    NSDictionary *profile = EnabledProfile();
    NSNumber *memory = ProfileNumber(profile, @"memory");
    if (!memory || memory.doubleValue <= 0) return %orig;
    return memory.unsignedLongLongValue;
}

- (NSUInteger)processorCount {
    NSDictionary *profile = EnabledProfile();
    NSNumber *cores = ProfileInteger(profile, @"cores", 1, 256);
    if (!cores) return %orig;
    return cores.unsignedIntegerValue;
}

- (NSUInteger)activeProcessorCount {
    NSDictionary *profile = EnabledProfile();
    NSNumber *cores = ProfileInteger(profile, @"cores", 1, 256);
    if (!cores) return %orig;
    return cores.unsignedIntegerValue;
}

- (NSOperatingSystemVersion)operatingSystemVersion {
    NSDictionary *profile = EnabledProfile();
    NSString *ios = ProfileOSVersion(profile);
    if (!ios) return %orig;
    NSArray<NSString *> *parts = [ios componentsSeparatedByString:@"."];
    NSOperatingSystemVersion version = { parts.count > 0 ? parts[0].integerValue : 0,
        parts.count > 1 ? parts[1].integerValue : 0,
        parts.count > 2 ? parts[2].integerValue : 0 };
    return version;
}

- (NSString *)operatingSystemVersionString {
    NSDictionary *profile = EnabledProfile();
    NSString *ios = ProfileOSVersion(profile);
    if (!ios) return %orig;
    return [@"Version " stringByAppendingString:ios];
}

- (BOOL)isOperatingSystemAtLeastVersion:(NSOperatingSystemVersion)version {
    if (!FakeEnabled()) return %orig;
    NSOperatingSystemVersion current = [self operatingSystemVersion];
    if (current.majorVersion != version.majorVersion) return current.majorVersion > version.majorVersion;
    if (current.minorVersion != version.minorVersion) return current.minorVersion > version.minorVersion;
    return current.patchVersion >= version.patchVersion;
}

%end

static int CopySysctlScalar(const void *value, size_t valueSize, void *oldp, size_t *oldlenp) {
    if (!oldlenp) { errno = EINVAL; return -1; }
    if (!oldp) { *oldlenp = valueSize; return 0; }
    if (*oldlenp < valueSize) { *oldlenp = valueSize; errno = ENOMEM; return -1; }
    memcpy(oldp, value, valueSize);
    *oldlenp = valueSize;
    return 0;
}

%hookf(int, sysctlbyname, const char *name, void *oldp, size_t *oldlenp, void *newp, size_t newlen) {
    if (!name || newp) return %orig;
    NSDictionary *profile = EnabledProfile();
    if (!profile) return %orig;
    if (strcmp(name, "hw.memsize") == 0) {
        NSNumber *memoryValue = ProfileNumber(profile, @"memory");
        if (!memoryValue || memoryValue.doubleValue <= 0) return %orig;
        uint64_t memory = memoryValue.unsignedLongLongValue;
        return CopySysctlScalar(&memory, sizeof(memory), oldp, oldlenp);
    }
    if (strcmp(name, "hw.ncpu") == 0 || strcmp(name, "hw.physicalcpu") == 0 || strcmp(name, "hw.logicalcpu") == 0) {
        NSNumber *coreValue = ProfileInteger(profile, @"cores", 1, 256);
        if (!coreValue) return %orig;
        int cores = coreValue.intValue;
        return CopySysctlScalar(&cores, sizeof(cores), oldp, oldlenp);
    }
    if (strcmp(name, "kern.boottime") == 0) {
        NSNumber *uptimeValue = ProfileNumber(profile, @"uptime");
        if (!uptimeValue || uptimeValue.doubleValue < 0) return %orig;
        NSTimeInterval now = NSDate.date.timeIntervalSince1970;
        NSTimeInterval uptime = uptimeValue.doubleValue;
        if (uptime > now) uptime = now;
        struct timeval boot = { (time_t)(now - uptime), 0 };
        return CopySysctlScalar(&boot, sizeof(boot), oldp, oldlenp);
    }
    NSString *value = nil;
    if (strcmp(name, "hw.machine") == 0) value = ProfileString(profile, @"model");
    else if (strcmp(name, "hw.model") == 0) value = ProfileString(profile, @"board");
    else if (strcmp(name, "kern.osproductversion") == 0) value = ProfileOSVersion(profile);
    else if (strcmp(name, "kern.osrelease") == 0) value = ProfileString(profile, @"darwin");
    else if (strcmp(name, "kern.version") == 0) {
        NSString *darwin = ProfileString(profile, @"darwin");
        NSString *build = ProfileString(profile, @"build");
        if (darwin && build) value = [NSString stringWithFormat:@"Darwin Kernel Version %@: H2; root:xnu-%@/RELEASE_ARM64", darwin, build];
    }
    if (!value) return %orig;
    const char *text = value.UTF8String;
    size_t required = strlen(text) + 1;
    if (!oldlenp) { errno = EINVAL; return -1; }
    if (!oldp) { *oldlenp = required; return 0; }
    if (*oldlenp < required) { *oldlenp = required; errno = ENOMEM; return -1; }
    memcpy(oldp, text, required);
    *oldlenp = required;
    return 0;
}

%hookf(int, uname, struct utsname *name) {
    int result = %orig;
    if (result == 0 && name) {
        NSDictionary *profile = EnabledProfile();
        const char *model = (ProfileString(profile, @"model") ?: @"").UTF8String;
        const char *darwin = (ProfileString(profile, @"darwin") ?: @"").UTF8String;
        const char *build = (ProfileString(profile, @"build") ?: @"").UTF8String;
        model = model ?: "";
        darwin = darwin ?: "";
        build = build ?: "";
        if (!*model || !*darwin || !*build) return result;
        snprintf(name->machine, sizeof(name->machine), "%s", model);
        snprintf(name->release, sizeof(name->release), "%s", darwin);
        snprintf(name->version, sizeof(name->version), "Darwin Kernel Version %s: H2; root:xnu-%s/RELEASE_ARM64", darwin, build);
    }
    return result;
}

%hookf(CFArrayRef, CNCopySupportedInterfaces) {
    if (!EnabledProfile()) return %orig;
    NSArray *interfaces = @[ @"en0" ];
    return (CFArrayRef)CFBridgingRetain(interfaces);
}

%hookf(CFDictionaryRef, CNCopyCurrentNetworkInfo, CFStringRef interfaceName) {
    NSDictionary *profile = EnabledProfile();
    if (!profile) return %orig;
    NSString *ssid = ProfileString(profile, @"ssid") ?: @"";
    NSString *bssid = ProfileString(profile, @"bssid") ?: @"";
    NSDictionary *network = @{
        (__bridge NSString *)kCNNetworkInfoKeySSID: ssid,
        (__bridge NSString *)kCNNetworkInfoKeyBSSID: bssid,
        (__bridge NSString *)kCNNetworkInfoKeySSIDData: [ssid dataUsingEncoding:NSUTF8StringEncoding] ?: [NSData data]
    };
    return (CFDictionaryRef)CFBridgingRetain(network);
}

%group MobileGestalt
%hookf(CFTypeRef, MGCopyAnswer, CFStringRef key) {
    if (!key) return %orig;
    NSDictionary *profile = EnabledProfile();
    if (!profile) return %orig;
    NSString *answer = nil;
    if (CFStringCompare(key, CFSTR("HardwareModel"), 0) == kCFCompareEqualTo) answer = ProfileString(profile, @"board");
    else if (CFStringCompare(key, CFSTR("ProductType"), 0) == kCFCompareEqualTo) answer = ProfileString(profile, @"model");
    else if (CFStringCompare(key, CFSTR("ProductVersion"), 0) == kCFCompareEqualTo) answer = ProfileOSVersion(profile);
    else if (CFStringCompare(key, CFSTR("InternationalMobileEquipmentIdentity"), 0) == kCFCompareEqualTo) answer = ProfileString(profile, @"imei");
    else if (CFStringCompare(key, CFSTR("InternationalMobileEquipmentIdentity2"), 0) == kCFCompareEqualTo) answer = ProfileString(profile, @"imei2");
    else if (CFStringCompare(key, CFSTR("DeviceClass"), 0) == kCFCompareEqualTo) answer = @"iPhone";
    else if (CFStringCompare(key, CFSTR("DeviceName"), 0) == kCFCompareEqualTo) answer = ProfileString(profile, @"name");
    else if (CFStringCompare(key, CFSTR("UserAssignedDeviceName"), 0) == kCFCompareEqualTo) answer = ProfileString(profile, @"name");
    else if (CFStringCompare(key, CFSTR("CPUArchitecture"), 0) == kCFCompareEqualTo) answer = @"arm64";
    if ([answer isKindOfClass:NSString.class]) return CFStringCreateCopy(kCFAllocatorDefault, (__bridge CFStringRef)answer);
    return %orig;
}
%end

%group WebUA
%hook WKWebView

- (instancetype)initWithFrame:(CGRect)frame configuration:(WKWebViewConfiguration *)configuration {
    ConfigureWebView(configuration);
    WKWebView *webView = %orig;
    if (webView) {
        TrackWebView(webView);
        ApplyWebUserAgent(webView);
    }
    return webView;
}

- (WKNavigation *)loadRequest:(NSURLRequest *)request {
    ApplyWebUserAgent(self);
    NSString *scheme = request.URL.scheme.lowercaseString;
    NSDictionary<NSString *, id> *profile = WebEnabledProfile();
    if (profile && ([@"https" isEqualToString:scheme] || [@"http" isEqualToString:scheme])) {
        NSMutableURLRequest *fakeRequest = [request mutableCopy];
        [fakeRequest setValue:WebUserAgentForProfile(profile) forHTTPHeaderField:@"User-Agent"];
        return %orig(fakeRequest);
    }
    return %orig;
}

- (WKNavigation *)loadHTMLString:(NSString *)string baseURL:(NSURL *)baseURL {
    ApplyWebUserAgent(self);
    return %orig;
}

- (WKNavigation *)reload {
    ApplyWebUserAgent(self);
    return %orig;
}

- (void)setCustomUserAgent:(NSString *)userAgent {
    if (SettingWebUserAgent) return %orig;
    NSDictionary<NSString *, id> *profile = WebEnabledProfile();
    if (!profile) {
        objc_setAssociatedObject(self, &OriginalUserAgentKey, nil, OBJC_ASSOCIATION_RETAIN_NONATOMIC);
        return %orig;
    }
    objc_setAssociatedObject(self, &OriginalUserAgentKey, userAgent ?: NSNull.null, OBJC_ASSOCIATION_RETAIN_NONATOMIC);
    return %orig(WebUserAgentForProfile(profile));
}

%end
%end

%group WebKitProxy
%hookf(CFDictionaryRef, CFNetworkCopySystemProxySettings) {
    NSDictionary<NSString *, id> *settings = ProxyDictionaryForCurrentProcess();
    return settings ? (CFDictionaryRef)CFRetain((__bridge CFDictionaryRef)settings) : %orig;
}
%end

%ctor {
    NSString *bundleID = [NSBundle mainBundle].bundleIdentifier;
    BOOL webKitProcess = [bundleID isEqualToString:@"com.apple.WebKit.Networking"] ||
                         [bundleID isEqualToString:@"com.apple.WebKit.WebContent"];
    if (webKitProcess) {
        %init(WebKitProxy);
        return;
    }
    if (IsExcludedBundle(bundleID)) return;
    dlopen("/System/Library/Frameworks/WebKit.framework/WebKit", RTLD_LAZY);
    TrackedWebViews = [NSHashTable weakObjectsHashTable];
    NSString *runtimeName = [@"com.h2phone.runtime." stringByAppendingString:bundleID];
    notify_register_dispatch(runtimeName.UTF8String, &RuntimeNotificationToken, dispatch_get_main_queue(), ^(int token) {
        RefreshTrackedWebViews();
    });
    %init(WebUA);
    if ([bundleID isEqualToString:SafariBundleID]) {
        return;
    }
    dlopen("/System/Library/Frameworks/AdSupport.framework/AdSupport", RTLD_LAZY);
    dlopen("/System/Library/Frameworks/CoreLocation.framework/CoreLocation", RTLD_LAZY);
    dlopen("/System/Library/Frameworks/CoreTelephony.framework/CoreTelephony", RTLD_LAZY);
    dlopen("/System/Library/Frameworks/CoreMotion.framework/CoreMotion", RTLD_LAZY);
    %init;
    void *gestalt = dlopen("/usr/lib/libMobileGestalt.dylib", RTLD_LAZY);
    void *copyAnswer = gestalt ? dlsym(gestalt, "MGCopyAnswer") : NULL;
    if (copyAnswer) %init(MobileGestalt, MGCopyAnswer = copyAnswer);
}
