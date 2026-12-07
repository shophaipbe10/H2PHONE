#import <Foundation/Foundation.h>

NS_ASSUME_NONNULL_BEGIN
@interface H2WebRTCService : NSObject
+ (instancetype)shared;
- (nullable NSString *)answerForOffer:(NSString *)offer error:(NSString * _Nullable * _Nullable)error;
@end
NS_ASSUME_NONNULL_END
