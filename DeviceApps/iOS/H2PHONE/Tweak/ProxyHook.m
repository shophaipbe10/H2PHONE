#import <Foundation/Foundation.h>
#import <CFNetwork/CFNetwork.h>
#import <notify.h>
#import <objc/runtime.h>

static NSString * const ProxyConfigPath = @"/var/mobile/Library/Preferences/com.h2phone.proxy.plist";
// CFNetwork marks several proxy constants unavailable in the iOS SDK even
// though NSURLSessionConfiguration accepts their dictionary key names.
static NSString * const ProxyHTTPEnableKey = @"HTTPEnable";
static NSString * const ProxyHTTPHostKey = @"HTTPProxy";
static NSString * const ProxyHTTPPortKey = @"HTTPPort";
static NSString * const ProxyHTTPSEnableKey = @"HTTPSEnable";
static NSString * const ProxyHTTPSHostKey = @"HTTPSProxy";
static NSString * const ProxyHTTPSPortKey = @"HTTPSPort";
static NSString * const ProxySOCKSEnableKey = @"SOCKSEnable";
static NSString * const ProxySOCKSHostKey = @"SOCKSProxy";
static NSString * const ProxySOCKSPortKey = @"SOCKSPort";
static NSString * const ProxySOCKSVersionKey = @"SOCKSVersion";
static NSDictionary *CachedProxyConfig;
static dispatch_queue_t ProxyConfigQueue;

static BOOL IsWebKitNetworkProcess(NSString *bundleID) {
    return [bundleID isEqualToString:@"com.apple.WebKit.Networking"] ||
           [bundleID isEqualToString:@"com.apple.WebKit.WebContent"];
}

static NSDictionary *LoadProxyConfig(void) {
    __block NSDictionary *value;
    dispatch_sync(ProxyConfigQueue, ^{ value = CachedProxyConfig; });
    return value;
}

static void ReloadProxyConfig(void) {
    NSDictionary *value = [NSDictionary dictionaryWithContentsOfFile:ProxyConfigPath];
    if (![value isKindOfClass:NSDictionary.class] || ![value[@"schema"] isEqual:@1]) value = nil;
    dispatch_barrier_sync(ProxyConfigQueue, ^{ CachedProxyConfig = value; });
}

static BOOL ProxyEnabledForCurrentApp(NSDictionary *config) {
    if (![config[@"enabled"] boolValue]) return NO;
    NSString *host = config[@"host"];
    NSInteger port = [config[@"port"] integerValue];
    if (![host isKindOfClass:NSString.class] || host.length == 0 || port < 1 || port > 65535) return NO;
    if ([config[@"allApps"] boolValue]) return YES;
    NSString *bundleID = NSBundle.mainBundle.bundleIdentifier;
    NSString *targetBundleID = IsWebKitNetworkProcess(bundleID) ? @"com.apple.mobilesafari" : bundleID;
    return targetBundleID.length > 0 && [config[@"bundleIDs"] containsObject:targetBundleID];
}

static NSDictionary *ConnectionProxyDictionary(void) {
    NSDictionary *config = LoadProxyConfig();
    if (!ProxyEnabledForCurrentApp(config)) return nil;
    NSString *host = config[@"host"];
    NSNumber *port = config[@"port"];
    NSMutableDictionary *proxy = [NSMutableDictionary dictionary];
    if ([config[@"type"] isEqualToString:@"socks5"]) {
        proxy[ProxySOCKSEnableKey] = @YES; proxy[ProxySOCKSHostKey] = host;
        proxy[ProxySOCKSPortKey] = port; proxy[ProxySOCKSVersionKey] = @"5";
        if ([config[@"username"] length]) proxy[@"SOCKSUser"] = config[@"username"];
        if ([config[@"password"] length]) proxy[@"SOCKSPassword"] = config[@"password"];
    } else {
        proxy[ProxyHTTPEnableKey] = @YES; proxy[ProxyHTTPHostKey] = host;
        proxy[ProxyHTTPPortKey] = port; proxy[ProxyHTTPSEnableKey] = @YES;
        proxy[ProxyHTTPSHostKey] = host; proxy[ProxyHTTPSPortKey] = port;
        if ([config[@"username"] length]) {
            proxy[@"HTTPUser"] = config[@"username"];
            proxy[@"HTTPSUser"] = config[@"username"];
        }
        if ([config[@"password"] length]) {
            proxy[@"HTTPPassword"] = config[@"password"];
            proxy[@"HTTPSPassword"] = config[@"password"];
        }
    }
    return proxy;
}

NSDictionary<NSString *, id> *ProxyDictionaryForCurrentProcess(void) {
    return ConnectionProxyDictionary();
}

@implementation NSURLSessionConfiguration (Proxy)
+ (void)h2_installProxyHook {
    static dispatch_once_t onceToken;
    dispatch_once(&onceToken, ^{
        for (NSString *name in @[@"defaultSessionConfiguration", @"ephemeralSessionConfiguration", @"backgroundSessionConfigurationWithIdentifier:"]) {
            SEL original = NSSelectorFromString(name), replacement = NSSelectorFromString([@"h2_proxy_" stringByAppendingString:name]);
            Method a = class_getClassMethod(self, original), b = class_getClassMethod(self, replacement);
            if (a && b) method_exchangeImplementations(a, b);
        }
    });
}
+ (NSURLSessionConfiguration *)h2_proxy_defaultSessionConfiguration {
    NSURLSessionConfiguration *value = [self h2_proxy_defaultSessionConfiguration];
    NSDictionary *proxy = ConnectionProxyDictionary(); if (proxy) value.connectionProxyDictionary = proxy; return value;
}
+ (NSURLSessionConfiguration *)h2_proxy_ephemeralSessionConfiguration {
    NSURLSessionConfiguration *value = [self h2_proxy_ephemeralSessionConfiguration];
    NSDictionary *proxy = ConnectionProxyDictionary(); if (proxy) value.connectionProxyDictionary = proxy; return value;
}
+ (NSURLSessionConfiguration *)h2_proxy_backgroundSessionConfigurationWithIdentifier:(NSString *)identifier {
    NSURLSessionConfiguration *value = [self h2_proxy_backgroundSessionConfigurationWithIdentifier:identifier];
    NSDictionary *proxy = ConnectionProxyDictionary(); if (proxy) value.connectionProxyDictionary = proxy; return value;
}
@end

__attribute__((constructor)) static void InitializeProxyHook(void) {
    NSString *bundleID = NSBundle.mainBundle.bundleIdentifier;
    if (bundleID.length == 0 || [bundleID isEqualToString:@"com.h2phone.app"] || [bundleID isEqualToString:@"com.h2phone.dev"]) return;
    ProxyConfigQueue = dispatch_queue_create("com.h2phone.proxy.config", DISPATCH_QUEUE_CONCURRENT); ReloadProxyConfig();
    int token = 0;
    notify_register_dispatch("com.h2phone.proxy.changed", &token, dispatch_get_global_queue(QOS_CLASS_UTILITY, 0), ^(int _) { ReloadProxyConfig(); });
    [NSURLSessionConfiguration h2_installProxyHook];
}
