#import <Foundation/Foundation.h>
#import <UIKit/UIKit.h>
NS_ASSUME_NONNULL_BEGIN
@interface ProbeInjector : NSObject
+ (NSDictionary *)capabilities;
- (void)submit:(NSString *)phase mode:(NSString *)mode from:(CGPoint)from to:(CGPoint)to completion:(void (^)(NSError * _Nullable))completion NS_SWIFT_NAME(submit(_:mode:from:to:completion:));
@end
NS_ASSUME_NONNULL_END
