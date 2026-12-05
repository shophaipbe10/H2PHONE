#import <Foundation/Foundation.h>

NS_ASSUME_NONNULL_BEGIN
@interface H2ProxyConfigService : NSObject
+ (NSDictionary<NSString *, id> *)configuration;
+ (BOOL)saveConfiguration:(NSDictionary<NSString *, id> *)configuration failureMessage:(NSString * _Nullable * _Nullable)failureMessage;
@end
NS_ASSUME_NONNULL_END
