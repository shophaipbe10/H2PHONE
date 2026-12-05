#import <Foundation/Foundation.h>

NS_ASSUME_NONNULL_BEGIN

@interface AgentCredentials : NSObject
+ (NSDictionary<NSString *, NSString *> *)current;
+ (BOOL)tokenMatches:(NSString *)candidate;
+ (BOOL)pairingCodeMatches:(NSString *)candidate;
+ (NSDictionary<NSString *, NSString *> *)reset;
@end

NS_ASSUME_NONNULL_END
