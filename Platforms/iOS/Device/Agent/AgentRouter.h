#import <Foundation/Foundation.h>

NS_ASSUME_NONNULL_BEGIN

@interface AgentRouter : NSObject
+ (NSDictionary<NSString *, id> *)responseForRequest:(NSDictionary<NSString *, id> *)request;
@end

NS_ASSUME_NONNULL_END
