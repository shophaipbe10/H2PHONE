#import <Foundation/Foundation.h>

NS_ASSUME_NONNULL_BEGIN

@interface H2AppContainerResolver : NSObject
- (nullable NSURL *)dataContainerURLForBundleID:(NSString *)bundleID error:(NSError **)error;
- (nullable NSDictionary<NSString *, NSURL *> *)appGroupContainerURLsForBundleID:(NSString *)bundleID error:(NSError **)error;
- (nullable NSDictionary<NSString *, NSURL *> *)extensionDataContainerURLsForBundleID:(NSString *)bundleID error:(NSError **)error;

// Resolve the executable bundle and its installed extensions for process verification.
- (nullable NSURL *)bundleURLForBundleID:(NSString *)bundleID
                     extensionBundleURLs:(NSDictionary<NSString *, NSURL *> * _Nullable * _Nullable)extensionBundleURLs
                                    error:(NSError **)error;
@end

NS_ASSUME_NONNULL_END
