#import <Foundation/Foundation.h>

NS_ASSUME_NONNULL_BEGIN

@interface H2AgentCredentials : NSObject
+ (NSDictionary<NSString *, NSString *> *)current;
+ (NSDictionary<NSString *, NSString *> *)reset;
@end

NS_ASSUME_NONNULL_END
