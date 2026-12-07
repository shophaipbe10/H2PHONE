#import <Foundation/Foundation.h>

NS_ASSUME_NONNULL_BEGIN

FOUNDATION_EXPORT NSString * const ConfigChangedNotification;
FOUNDATION_EXPORT NSString * const LegacyDevBundleID;
FOUNDATION_EXPORT NSString * const SafariBundleID;

@interface H2ConfigManager : NSObject
+ (instancetype)sharedManager;
+ (NSArray<NSDictionary<NSString *, id> *> *)profiles;
+ (NSDictionary<NSString *, id> *)profileNamed:(NSString *)name;
- (NSDictionary<NSString *, id> *)snapshot;
- (BOOL)saveEnabled:(BOOL)enabled profile:(NSString *)profile error:(NSError **)error;
- (BOOL)activateGeneratedProfile:(NSDictionary<NSString *, id> *)profile enabledApps:(NSArray<NSString *> *)enabledApps error:(NSError **)error;
- (BOOL)restoreOriginal:(NSError **)error;
- (BOOL)setAppEnabled:(BOOL)enabled bundleID:(NSString *)bundleID error:(NSError **)error;
- (BOOL)isFakeActiveForBundleID:(NSString *)bundleID;
- (NSDictionary<NSString *, id> *)effectiveConfigForBundleID:(NSString *)bundleID;
- (void)publishRuntimeState;
- (void)appendLog:(NSString *)message;
- (NSArray<NSString *> *)recentLogs;
@end

NS_ASSUME_NONNULL_END
