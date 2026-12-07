#import <Foundation/Foundation.h>

NS_ASSUME_NONNULL_BEGIN
@interface H2ScreenBackend : NSObject
+ (instancetype)shared;
- (NSDictionary<NSString *, id> *)capabilities;
- (nullable NSData *)captureJPEGWithQuality:(CGFloat)quality error:(NSString * _Nullable * _Nullable)error;
- (BOOL)tapAtX:(double)x y:(double)y;
- (BOOL)swipeFromX:(double)startX y:(double)startY toX:(double)endX y:(double)endY duration:(double)duration;
- (BOOL)touchBeginAtX:(double)x y:(double)y touchID:(NSUInteger)touchID;
- (BOOL)touchMoveToX:(double)x y:(double)y touchID:(NSUInteger)touchID;
- (BOOL)touchEndAtX:(double)x y:(double)y touchID:(NSUInteger)touchID;
- (BOOL)multiTouchWithPoints:(NSArray<NSDictionary *> *)points phase:(NSUInteger)phase;
@end
NS_ASSUME_NONNULL_END
