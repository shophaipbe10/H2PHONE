#import "H2InstalledAppService.h"
#import "H2AppDataBackupTypes.h"
#import "H2ConfigManager.h"
#import "H2AppContainerResolver.h"
#import <UIKit/UIKit.h>
#import <dlfcn.h>
#import <objc/message.h>

@implementation H2InstalledAppService

+ (nullable NSNumber *)includedDataSizeAtURL:(NSURL *)rootURL {
    NSArray<NSURLResourceKey> *keys = @[NSURLIsDirectoryKey, NSURLIsRegularFileKey, NSURLIsSymbolicLinkKey, NSURLTotalFileAllocatedSizeKey, NSURLFileAllocatedSizeKey, NSURLFileSizeKey];
    NSDirectoryEnumerator<NSURL *> *enumerator = [NSFileManager.defaultManager enumeratorAtURL:rootURL includingPropertiesForKeys:keys options:0 errorHandler:^BOOL(__unused NSURL *url, __unused NSError *error) {
        return YES;
    }];
    if (!enumerator) return nil;
    NSString *rootPath = rootURL.path;
    uint64_t total = 0;
    for (NSURL *url in enumerator) {
        NSString *path = url.path;
        if (![path hasPrefix:[rootPath stringByAppendingString:@"/"]]) continue;
        NSString *relative = [path substringFromIndex:rootPath.length + 1];
        NSNumber *isDirectory = nil, *isRegularFile = nil, *isSymbolicLink = nil;
        NSNumber *totalAllocated = nil, *allocated = nil, *logical = nil;
        [url getResourceValue:&isDirectory forKey:NSURLIsDirectoryKey error:nil];
        if (!BackupShouldIncludeRelativePath(relative)) {
            if (isDirectory.boolValue) [enumerator skipDescendants];
            continue;
        }
        [url getResourceValue:&isSymbolicLink forKey:NSURLIsSymbolicLinkKey error:nil];
        if (isSymbolicLink.boolValue) continue;
        [url getResourceValue:&isRegularFile forKey:NSURLIsRegularFileKey error:nil];
        if (!isRegularFile.boolValue) continue;
        [url getResourceValue:&totalAllocated forKey:NSURLTotalFileAllocatedSizeKey error:nil];
        [url getResourceValue:&allocated forKey:NSURLFileAllocatedSizeKey error:nil];
        [url getResourceValue:&logical forKey:NSURLFileSizeKey error:nil];
        total += (totalAllocated ?: allocated ?: logical ?: @0).unsignedLongLongValue;
        if (total > INT64_MAX) return @(INT64_MAX);
    }
    return @((int64_t)total);
}

+ (nullable NSNumber *)dataSizeForBundleID:(NSString *)bundleID {
    @autoreleasepool {
        H2AppContainerResolver *resolver = [H2AppContainerResolver new];
        NSError *error = nil;
        NSURL *mainContainer = [resolver dataContainerURLForBundleID:bundleID error:&error];
        if (!mainContainer) return nil;
        NSNumber *mainSize = [self includedDataSizeAtURL:mainContainer];
        if (!mainSize) return nil;
        NSDictionary<NSString *, NSURL *> *groups = [resolver appGroupContainerURLsForBundleID:bundleID error:&error];
        if (!groups) return nil;
        uint64_t total = mainSize.unsignedLongLongValue;
        for (NSURL *groupURL in groups.allValues) {
            NSNumber *groupSize = [self includedDataSizeAtURL:groupURL];
            if (!groupSize) continue;
            uint64_t value = groupSize.unsignedLongLongValue;
            total = value > UINT64_MAX - total ? UINT64_MAX : total + value;
            if (total > INT64_MAX) return @(INT64_MAX);
        }
        return @((int64_t)total);
    }
}

+ (nullable NSData *)thumbnailPNGDataForImage:(UIImage *)image {
    UIGraphicsImageRendererFormat *format = [UIGraphicsImageRendererFormat preferredFormat];
    format.scale = 1.0;
    format.opaque = NO;
    UIGraphicsImageRenderer *renderer = [[UIGraphicsImageRenderer alloc] initWithSize:CGSizeMake(60, 60) format:format];
    UIImage *thumbnail = [renderer imageWithActions:^(__unused UIGraphicsImageRendererContext *context) {
        [image drawInRect:CGRectMake(0, 0, 60, 60)];
    }];
    return UIImagePNGRepresentation(thumbnail);
}

+ (nullable NSData *)iconPNGDataForBundleID:(NSString *)bundleID {
    @try {
        @autoreleasepool {
            SEL selector = NSSelectorFromString(@"_applicationIconImageForBundleIdentifier:format:scale:");
            if (![UIImage respondsToSelector:selector]) return nil;
            UIImage *icon = ((UIImage *(*)(id, SEL, id, NSInteger, CGFloat))objc_msgSend)(
                UIImage.class,
                selector,
                bundleID,
                2,
                UIScreen.mainScreen.scale
            );
            return icon ? [self thumbnailPNGDataForImage:icon] : nil;
        }
    } @catch (__unused NSException *exception) {
        return nil;
    }
}

+ (NSArray<NSDictionary<NSString *, id> *> *)installedApplications {
    dlopen("/System/Library/Frameworks/MobileCoreServices.framework/MobileCoreServices", RTLD_LAZY);
    Class workspaceClass = NSClassFromString(@"LSApplicationWorkspace");
    SEL defaultSelector = NSSelectorFromString(@"defaultWorkspace");
    id workspace = [workspaceClass respondsToSelector:defaultSelector]
        ? ((id (*)(id, SEL))objc_msgSend)(workspaceClass, defaultSelector)
        : nil;
    SEL listSelector = NSSelectorFromString(@"allInstalledApplications");
    NSArray *proxies = [workspace respondsToSelector:listSelector]
        ? ((id (*)(id, SEL))objc_msgSend)(workspace, listSelector)
        : @[];
    NSSet *enabledApps = [NSSet setWithArray:[H2ConfigManager.sharedManager snapshot][@"enabledApps"] ?: @[]];
    NSMutableArray<NSDictionary<NSString *, id> *> *items = [NSMutableArray array];

    for (id proxy in proxies) {
        @try {
            NSString *bundleID = [proxy valueForKey:@"applicationIdentifier"];
            NSString *type = [proxy valueForKey:@"applicationType"];
            BOOL legacyH2DEV = [bundleID isEqualToString:LegacyDevBundleID] || [bundleID isEqualToString:@"com.h2phone.devicetest"];
            BOOL allowedSystemApp = [bundleID isEqualToString:SafariBundleID];
            if (![bundleID isKindOfClass:NSString.class] ||
                (![type isEqualToString:@"User"] && !allowedSystemApp) ||
                [bundleID isEqualToString:@"com.h2phone.app"] || legacyH2DEV) continue;

            NSString *localizedName = [proxy valueForKey:@"localizedName"];
            NSString *name = [localizedName isKindOfClass:NSString.class] && localizedName.length
                ? localizedName
                : bundleID;
            NSMutableDictionary<NSString *, id> *item = [@{
                @"id": bundleID,
                @"name": name,
                @"fakeInfo": @([enabledApps containsObject:bundleID]),
                @"backupEligible": @(BackupIsEligibleApplication(bundleID, type))
            } mutableCopy];
            [items addObject:item];
        } @catch (__unused NSException *exception) {
            continue;
        }
    }

    BOOL hasSafari = [items indexOfObjectPassingTest:^BOOL(NSDictionary *item, NSUInteger index, BOOL *stop) {
        return [item[@"id"] isEqualToString:SafariBundleID];
    }] != NSNotFound;
    if (!hasSafari) {
        NSMutableDictionary<NSString *, id> *safari = [@{
            @"id": SafariBundleID,
            @"name": @"Safari",
            @"fakeInfo": @([enabledApps containsObject:SafariBundleID]),
            @"backupEligible": @NO
        } mutableCopy];
        [items addObject:safari];
    }

    [items sortUsingComparator:^NSComparisonResult(NSDictionary *left, NSDictionary *right) {
        return [left[@"name"] localizedCaseInsensitiveCompare:right[@"name"]];
    }];
    return items;
}

@end
