#import "H2AppContainerResolver.h"
#import "H2AppDataBackupTypes.h"
#import <dlfcn.h>
#import <limits.h>
#import <objc/message.h>
#import <stdlib.h>
#import <string.h>
#import <sys/stat.h>

static NSString * const ApplicationDataRoot = @"/private/var/mobile/Containers/Data/Application";
static NSString * const ApplicationBundleRoot = @"/private/var/containers/Bundle/Application";
static NSString * const AppGroupRoot = @"/private/var/mobile/Containers/Shared/AppGroup";
static NSString * const PluginDataRoot = @"/private/var/mobile/Containers/Data/PluginKitPlugin";

typedef NS_ENUM(NSInteger, AppContainerError) {
    AppContainerAppUnavailable = 101,
    AppContainerIneligibleApp,
    AppContainerInvalidDataDirectory,
    AppContainerInvalidBundleDirectory,
    AppContainerUnverifiedExtensions,
};

static void SetContainerError(NSError **error, AppContainerError code, NSString *message) {
    if (error) {
        *error = [NSError errorWithDomain:BackupErrorDomain code:code
                                 userInfo:@{NSLocalizedDescriptionKey: message}];
    }
}

static id LaunchServicesValue(id proxy, NSString *name) {
    SEL selector = NSSelectorFromString(name);
    return [proxy respondsToSelector:selector] ? ((id (*)(id, SEL))objc_msgSend)(proxy, selector) : nil;
}

static NSURL *CanonicalDirectoryURL(NSURL *URL) {
    if (![URL isKindOfClass:NSURL.class] || !URL.isFileURL || URL.host.length != 0) return nil;

    NSURL *standardURL = URL.URLByStandardizingPath;
    NSString *standardPath = standardURL.path;
    const char *originalPath = URL.fileSystemRepresentation;
    if (![standardPath hasPrefix:@"/"] || !originalPath) return nil;

    char resolved[PATH_MAX];
    struct stat attributes;
    if (!realpath(originalPath, resolved) ||
        stat(resolved, &attributes) != 0 || !S_ISDIR(attributes.st_mode)) return nil;

    NSString *path = [NSFileManager.defaultManager stringWithFileSystemRepresentation:resolved length:strlen(resolved)];
    if ([standardPath hasPrefix:@"/var/"]) standardPath = [@"/private" stringByAppendingString:standardPath];
    if (![standardPath isEqualToString:path]) return nil;
    return [NSURL fileURLWithPath:path isDirectory:YES];
}

@implementation H2AppContainerResolver

- (id)eligibleApplicationProxyForBundleID:(NSString *)bundleID error:(NSError **)error {
    if (!BackupSafeComponent(bundleID)) {
        SetContainerError(error, AppContainerIneligibleApp, @"The selected application is not eligible for backup.");
        return nil;
    }

    static dispatch_once_t loadLaunchServices;
    dispatch_once(&loadLaunchServices, ^{
        dlopen("/System/Library/Frameworks/MobileCoreServices.framework/MobileCoreServices", RTLD_LAZY | RTLD_LOCAL);
        if (!NSClassFromString(@"LSApplicationProxy")) {
            dlopen("/System/Library/Frameworks/CoreServices.framework/CoreServices", RTLD_LAZY | RTLD_LOCAL);
        }
    });

    Class proxyClass = NSClassFromString(@"LSApplicationProxy");
    SEL lookup = NSSelectorFromString(@"applicationProxyForIdentifier:");
    id proxy = [proxyClass respondsToSelector:lookup] ? ((id (*)(id, SEL, id))objc_msgSend)(proxyClass, lookup, bundleID) : nil;
    SEL installed = NSSelectorFromString(@"isInstalled");
    id applicationID = LaunchServicesValue(proxy, @"applicationIdentifier");
    if (![proxy respondsToSelector:installed] || !((BOOL (*)(id, SEL))objc_msgSend)(proxy, installed) ||
        ![applicationID isKindOfClass:NSString.class] || ![bundleID isEqualToString:applicationID]) {
        SetContainerError(error, AppContainerAppUnavailable, @"The selected installed application could not be found.");
        return nil;
    }
    id applicationType = LaunchServicesValue(proxy, @"applicationType");
    if (!BackupIsEligibleApplication(bundleID, applicationType)) {
        SetContainerError(error, AppContainerIneligibleApp, @"The selected application is not eligible for backup.");
        return nil;
    }
    return proxy;
}

- (nullable NSURL *)dataContainerURLForBundleID:(NSString *)bundleID error:(NSError **)error {
    id proxy = [self eligibleApplicationProxyForBundleID:bundleID error:error];
    if (!proxy) return nil;

    NSURL *containerURL = CanonicalDirectoryURL(LaunchServicesValue(proxy, @"dataContainerURL"));
    if (![[containerURL.path stringByDeletingLastPathComponent] isEqualToString:ApplicationDataRoot]) containerURL = nil;
    if (!containerURL) {
        SetContainerError(error, AppContainerInvalidDataDirectory, @"The selected application's data container could not be verified.");
    }
    return containerURL;
}

- (nullable NSDictionary<NSString *, NSURL *> *)appGroupContainerURLsForBundleID:(NSString *)bundleID error:(NSError **)error {
    @try {
        id proxy = [self eligibleApplicationProxyForBundleID:bundleID error:error];
        if (!proxy) return nil;
        id rawGroups = LaunchServicesValue(proxy, @"groupContainerURLs");
        if (!rawGroups) return @{};
        if (![rawGroups isKindOfClass:NSDictionary.class]) {
            SetContainerError(error, AppContainerInvalidDataDirectory, @"The selected application's App Group containers could not be verified.");
            return nil;
        }
        NSMutableDictionary<NSString *, NSURL *> *groups = [NSMutableDictionary dictionary];
        for (id groupID in rawGroups) {
            NSURL *URL = CanonicalDirectoryURL(rawGroups[groupID]);
            if (!BackupSafeComponent(groupID) || ![[URL.path stringByDeletingLastPathComponent] isEqualToString:AppGroupRoot]) {
                SetContainerError(error, AppContainerInvalidDataDirectory, @"The selected application's App Group containers could not be verified.");
                return nil;
            }
            groups[groupID] = URL;
        }
        return [groups copy];
    } @catch (NSException *exception) {
        NSString *reason = exception.reason.length ? exception.reason : @"LaunchServices rejected the App Group lookup.";
        SetContainerError(error, AppContainerInvalidDataDirectory,
                            [NSString stringWithFormat:@"App Group lookup failed safely: %@", reason]);
        return nil;
    }
}

- (nullable NSDictionary<NSString *, NSURL *> *)extensionDataContainerURLsForBundleID:(NSString *)bundleID error:(NSError **)error {
    @try {
        id proxy = [self eligibleApplicationProxyForBundleID:bundleID error:error];
        if (!proxy) return nil;
        id plugins = LaunchServicesValue(proxy, @"plugInKitPlugins");
        if (![plugins isKindOfClass:NSArray.class]) {
            SetContainerError(error, AppContainerUnverifiedExtensions, @"The selected application's extension containers could not be verified.");
            return nil;
        }
        NSString *extensionPrefix = [bundleID stringByAppendingString:@"."];
        NSMutableDictionary<NSString *, NSURL *> *containers = [NSMutableDictionary dictionary];
        for (id plugin in plugins) {
            NSString *extensionID = LaunchServicesValue(plugin, @"bundleIdentifier");
            id rawURL = LaunchServicesValue(plugin, @"dataContainerURL");
            if (!rawURL) continue;
            NSURL *URL = CanonicalDirectoryURL(rawURL);
            if (!BackupSafeComponent(extensionID) || ![extensionID hasPrefix:extensionPrefix] ||
                ![[URL.path stringByDeletingLastPathComponent] isEqualToString:PluginDataRoot] || containers[extensionID]) {
                SetContainerError(error, AppContainerUnverifiedExtensions, @"The selected application's extension containers could not be verified.");
                return nil;
            }
            containers[extensionID] = URL;
        }
        return [containers copy];
    } @catch (NSException *exception) {
        NSString *reason = exception.reason.length ? exception.reason : @"LaunchServices rejected the extension-container lookup.";
        SetContainerError(error, AppContainerUnverifiedExtensions,
                            [NSString stringWithFormat:@"Extension-container lookup failed safely: %@", reason]);
        return nil;
    }
}

- (nullable NSURL *)bundleURLForBundleID:(NSString *)bundleID
                     extensionBundleURLs:(NSDictionary<NSString *, NSURL *> **)extensionBundleURLs
                                    error:(NSError **)error {
    id proxy = [self eligibleApplicationProxyForBundleID:bundleID error:error];
    if (!proxy) return nil;

    NSURL *bundleURL = CanonicalDirectoryURL(LaunchServicesValue(proxy, @"bundleURL"));
    NSString *bundleContainer = [bundleURL.path stringByDeletingLastPathComponent];
    if (![bundleURL.pathExtension isEqualToString:@"app"] ||
        ![[bundleContainer stringByDeletingLastPathComponent] isEqualToString:ApplicationBundleRoot]) {
        SetContainerError(error, AppContainerInvalidBundleDirectory, @"The selected application's installed bundle could not be verified.");
        return nil;
    }

    NSArray *plugins = LaunchServicesValue(proxy, @"plugInKitPlugins");
    if (![plugins isKindOfClass:NSArray.class]) {
        SetContainerError(error, AppContainerUnverifiedExtensions, @"The selected application's extensions could not be verified.");
        return nil;
    }
    NSString *bundlePrefix = [bundleURL.path stringByAppendingString:@"/"];
    NSString *extensionIDPrefix = [bundleID stringByAppendingString:@"."];
    NSMutableDictionary<NSString *, NSURL *> *extensionURLs = [NSMutableDictionary dictionary];
    for (id plugin in plugins) {
        NSURL *pluginURL = CanonicalDirectoryURL(LaunchServicesValue(plugin, @"bundleURL"));
        NSString *extensionBundleID = LaunchServicesValue(plugin, @"bundleIdentifier");
        if (![pluginURL.path hasPrefix:bundlePrefix] || ![pluginURL.pathExtension isEqualToString:@"appex"] ||
            !BackupSafeComponent(extensionBundleID) || ![extensionBundleID hasPrefix:extensionIDPrefix] ||
            extensionURLs[extensionBundleID] || [extensionURLs.allValues containsObject:pluginURL]) {
            SetContainerError(error, AppContainerUnverifiedExtensions, @"The selected application's extensions could not be verified.");
            return nil;
        }
        extensionURLs[extensionBundleID] = pluginURL;
    }
    if (extensionBundleURLs) *extensionBundleURLs = [extensionURLs copy];
    return bundleURL;
}

@end
