#import "H2AppDataBackupTypes.h"
#import "H2ConfigManager.h"

NSErrorDomain const BackupErrorDomain = @"com.h2phone.app.backup";

BOOL BackupIsEligibleApplication(NSString *bundleID, NSString *applicationType) {
    return BackupSafeComponent(bundleID) &&
           [applicationType isKindOfClass:NSString.class] &&
           [applicationType isEqualToString:@"User"] &&
           [bundleID caseInsensitiveCompare:@"com.h2phone.app"] != NSOrderedSame &&
           [bundleID caseInsensitiveCompare:LegacyDevBundleID] != NSOrderedSame &&
           [bundleID caseInsensitiveCompare:@"com.h2phone.devicetest"] != NSOrderedSame &&
           [bundleID caseInsensitiveCompare:SafariBundleID] != NSOrderedSame;
}

BOOL BackupSafeComponent(NSString *component) {
    if (![component isKindOfClass:NSString.class] || component.length == 0 ||
        [component isEqualToString:@"."] || [component isEqualToString:@".."]) {
        return NO;
    }
    for (NSUInteger index = 0; index < component.length; index++) {
        unichar character = [component characterAtIndex:index];
        if (character == 0 || character == '/' || character == '\\') return NO;
    }
    return YES;
}

BOOL BackupShouldIncludeRelativePath(NSString *relativePath) {
    if (![relativePath isKindOfClass:NSString.class]) return NO;

    NSArray<NSString *> *components = [relativePath componentsSeparatedByString:@"/"];
    for (NSString *component in components) {
        if (!BackupSafeComponent(component) ||
            [component.lowercaseString hasPrefix:@".com.apple.mobile_container_manager."]) {
            return NO;
        }
    }

    NSString *rootComponent = components.firstObject.lowercaseString;
    if ([rootComponent isEqualToString:@"tmp"]) return NO;
    return !(components.count > 1 &&
             [rootComponent isEqualToString:@"library"] &&
             [components[1].lowercaseString isEqualToString:@"caches"]);
}
