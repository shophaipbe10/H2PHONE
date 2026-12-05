#import <Foundation/Foundation.h>

NS_ASSUME_NONNULL_BEGIN

@interface H2AgentRouter : NSObject
+ (NSDictionary<NSString *, id> *)responseForRequest:(NSDictionary<NSString *, id> *)request;
+ (NSDictionary<NSString *, id> *)responseForRequest:(NSDictionary<NSString *, id> *)request localTransport:(BOOL)localTransport;
@end

NS_ASSUME_NONNULL_END
