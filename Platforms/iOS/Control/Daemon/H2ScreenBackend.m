// Capture/input adapter derived from IcliKit commit bd25a1d08ce951e10ac4ee572f432550525bd353.
// Copyright (c) 2026 OwnGoal Studio, MIT License.
#import "H2ScreenBackend.h"
#import <UIKit/UIKit.h>
#import <dlfcn.h>
#import <mach/mach_time.h>
#import <math.h>
#import <unistd.h>

OBJC_EXTERN UIImage *_UICreateScreenUIImage(void) NS_RETURNS_RETAINED;
typedef void *H2HIDClientRef;
typedef void *H2HIDEventRef;
static H2HIDClientRef (*HIDCreate)(CFAllocatorRef);
static void (*HIDDispatch)(H2HIDClientRef, H2HIDEventRef);
static H2HIDEventRef (*HIDDigitizer)(CFAllocatorRef, uint64_t, uint32_t, uint32_t, uint32_t, uint32_t, uint32_t, double, double, double, double, double, Boolean, Boolean, uint32_t);
static H2HIDEventRef (*HIDFinger)(CFAllocatorRef, uint64_t, uint32_t, uint32_t, uint32_t, double, double, double, double, double, Boolean, Boolean, uint32_t);
static void (*HIDAppend)(H2HIDEventRef, H2HIDEventRef, uint32_t);
static void (*HIDSetInteger)(H2HIDEventRef, uint32_t, int64_t);
static void (*HIDSetSender)(H2HIDEventRef, uint64_t);
enum { H2Range = 1u, H2Touch = 2u, H2Position = 4u, H2Integrated = (11u << 16) + 25u };
static const uint64_t H2Sender = 0x8000000817319372ULL;

@interface H2ScreenBackend () { H2HIDClientRef _hidClient; }
@end

@implementation H2ScreenBackend
+ (instancetype)shared { static H2ScreenBackend *value; static dispatch_once_t once; dispatch_once(&once, ^{ value = [self new]; }); return value; }

- (instancetype)init {
    if ((self = [super init])) {
        void *ioKit = dlopen("/System/Library/Frameworks/IOKit.framework/IOKit", RTLD_NOW);
#define H2SYM(v, n) v = ioKit ? (typeof(v))dlsym(ioKit, n) : NULL
        H2SYM(HIDCreate, "IOHIDEventSystemClientCreate"); H2SYM(HIDDispatch, "IOHIDEventSystemClientDispatchEvent");
        H2SYM(HIDDigitizer, "IOHIDEventCreateDigitizerEvent"); H2SYM(HIDFinger, "IOHIDEventCreateDigitizerFingerEvent");
        H2SYM(HIDAppend, "IOHIDEventAppendEvent"); H2SYM(HIDSetInteger, "IOHIDEventSetIntegerValue"); H2SYM(HIDSetSender, "IOHIDEventSetSenderID");
#undef H2SYM
        if (HIDCreate && HIDDispatch && HIDDigitizer && HIDFinger && HIDAppend && HIDSetInteger && HIDSetSender) _hidClient = HIDCreate(kCFAllocatorDefault);
    }
    return self;
}

- (NSDictionary<NSString *,id> *)capabilities {
    BOOL input = _hidClient != NULL;
    return @{ @"capture": @YES, @"tap": @(input), @"swipe": @(input), @"transport": @"jpeg-http-iclikit", @"port": @29482 };
}

- (NSData *)captureOnMainThread:(CGFloat)quality error:(NSString **)error {
    @autoreleasepool {
        if (UIScreen.mainScreen.bounds.size.width < 1) { if (error) *error = @"Màn hình chưa sẵn sàng để chụp."; return nil; }
        UIImage *raw = _UICreateScreenUIImage();
        if (!raw.CGImage) { if (error) *error = @"IcliKit không lấy được framebuffer UIKit."; return nil; }
        UIGraphicsBeginImageContextWithOptions(raw.size, YES, 1);
        [raw drawInRect:(CGRect){ CGPointZero, raw.size }];
        UIImage *baked = UIGraphicsGetImageFromCurrentImageContext();
        UIGraphicsEndImageContext();
        NSData *jpeg = baked ? UIImageJPEGRepresentation(baked, MIN(1, MAX(0.2, quality))) : nil;
        if (!jpeg.length && error) *error = [NSString stringWithFormat:@"IcliKit lấy được ảnh %.0fx%.0f nhưng UIKit không mã hóa được JPEG.", raw.size.width, raw.size.height];
        return jpeg;
    }
}

- (NSData *)captureJPEGWithQuality:(CGFloat)quality error:(NSString **)error {
    if (NSThread.isMainThread) return [self captureOnMainThread:quality error:error];
    __block NSData *data; __block NSString *message;
    dispatch_sync(dispatch_get_main_queue(), ^{ data = [self captureOnMainThread:quality error:&message]; });
    if (!data && error) *error = message;
    return data;
}

- (BOOL)dispatchX:(double)x y:(double)y phase:(NSUInteger)phase {
    if (!_hidClient) return NO;
    uint32_t mask = phase == 0 ? H2Range | H2Touch : phase == 1 ? H2Position : H2Touch;
    Boolean active = phase != 3; uint64_t timestamp = mach_absolute_time();
    H2HIDEventRef parent = HIDDigitizer(kCFAllocatorDefault, timestamp, 3, 0, 0, mask, 0, 0, 0, 0, 0, 0, active, active, 0);
    if (!parent) return NO;
    HIDSetInteger(parent, H2Integrated, 1);
    H2HIDEventRef finger = HIDFinger(kCFAllocatorDefault, timestamp, 0, 2, mask, x, y, 0, 0, 0, active, active, 0);
    if (finger) { HIDAppend(parent, finger, 0); CFRelease(finger); }
    HIDSetSender(parent, H2Sender); HIDDispatch(_hidClient, parent); CFRelease(parent); return YES;
}

- (BOOL)tapAtX:(double)x y:(double)y {
    if (!isfinite(x) || !isfinite(y) || x < 0 || x > 1 || y < 0 || y > 1 || ![self dispatchX:x y:y phase:0]) return NO;
    usleep(50000); return [self dispatchX:x y:y phase:3];
}

- (BOOL)swipeFromX:(double)sx y:(double)sy toX:(double)ex y:(double)ey duration:(double)duration {
    if (sx < 0 || sx > 1 || sy < 0 || sy > 1 || ex < 0 || ex > 1 || ey < 0 || ey > 1) return NO;
    duration = MAX(0.05, MIN(2, duration)); int steps = MAX(2, MIN(60, (int)(duration * 60)));
    if (![self dispatchX:sx y:sy phase:0]) return NO;
    for (int i = 1; i < steps; i++) { double p = (double)i / steps; if (![self dispatchX:sx + (ex-sx)*p y:sy + (ey-sy)*p phase:1]) return NO; usleep((useconds_t)(duration * 1000000 / steps)); }
    return [self dispatchX:ex y:ey phase:3];
}

- (void)dealloc { if (_hidClient) CFRelease((CFTypeRef)_hidClient); }
@end
