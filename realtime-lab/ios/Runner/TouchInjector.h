#import <Foundation/Foundation.h>
#import <UIKit/UIKit.h>

NS_ASSUME_NONNULL_BEGIN
// Experiment: retain pointer index 0 across separate XCTest syntheses.
// Successful submission is NOT proof that iOS preserves the contact.
@interface H2TouchInjector : NSObject
+ (BOOL)available NS_SWIFT_NAME(isAvailable());
- (void)submitPhase:(NSString *)phase from:(CGPoint)from to:(CGPoint)to completion:(void (^)(NSError * _Nullable error))completion NS_SWIFT_NAME(submit(phase:from:to:completion:));
@end
NS_ASSUME_NONNULL_END
