#import "H2ScreenCapture.h"

// H2Agent is a LaunchDaemon. UIApplication/keyWindow cannot capture the
// SpringBoard or other applications from this process. A device-tested
// RootHide capture/HID provider must be linked before these capabilities are
// enabled; returning failure here avoids fake success and respring risks.

@interface H2ScreenCapture ()
@property (atomic, assign) BOOL capturing;
@end

@implementation H2ScreenCapture

+ (instancetype)sharedInstance {
    static H2ScreenCapture *instance;
    static dispatch_once_t onceToken;
    dispatch_once(&onceToken, ^{ instance = [[self alloc] init]; });
    return instance;
}

- (NSDictionary<NSString *, id> *)capabilities {
    return @{
        @"capture": @NO,
        @"h264": @NO,
        @"touch": @NO,
        @"swipe": @NO,
        @"text": @NO,
        @"reason": @"Chưa cài backend capture/HID tương thích với thiết bị jailbreak này."
    };
}

- (BOOL)startCaptureOnPort:(int)port fps:(int)fps {
    (void)port; (void)fps;
    self.capturing = NO;
    NSLog(@"[H2ScreenCapture] Refused start: no verified system-screen backend");
    return NO;
}

- (void)stopCapture { self.capturing = NO; }
- (BOOL)isCapturing { return self.capturing; }

- (BOOL)sendTouchEvent:(int)type x:(float)x y:(float)y {
    (void)type; (void)x; (void)y;
    return NO;
}

- (BOOL)sendSwipeEvent:(float)startX startY:(float)startY endX:(float)endX endY:(float)endY duration:(float)duration {
    (void)startX; (void)startY; (void)endX; (void)endY; (void)duration;
    return NO;
}

- (BOOL)sendTextInput:(NSString *)text {
    (void)text;
    return NO;
}

@end
