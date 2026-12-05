#import <Foundation/Foundation.h>

@interface H2ScreenCapture : NSObject

+ (instancetype)sharedInstance;

- (BOOL)startCaptureOnPort:(int)port fps:(int)fps;
- (void)stopCapture;
- (BOOL)isCapturing;

- (NSDictionary<NSString *, id> *)capabilities;
- (BOOL)sendTouchEvent:(int)type x:(float)x y:(float)y;
- (BOOL)sendSwipeEvent:(float)startX startY:(float)startY endX:(float)endX endY:(float)endY duration:(float)duration;
- (BOOL)sendTextInput:(NSString *)text;

@end
