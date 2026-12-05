#import <Foundation/Foundation.h>

NS_ASSUME_NONNULL_BEGIN

@interface H2InstalledAppService : NSObject
+ (NSArray<NSDictionary<NSString *, id> *> *)installedApplications;
+ (nullable NSData *)iconPNGDataForBundleID:(NSString *)bundleID;
+ (nullable NSNumber *)dataSizeForBundleID:(NSString *)bundleID;
@end

NS_ASSUME_NONNULL_END
