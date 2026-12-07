// HID adapter derived from IcliKit commit bd25a1d08ce951e10ac4ee572f432550525bd353.
// Screen capture runs in the separately packaged upstream IcliKit executable,
// so a private-API failure cannot terminate the HTTP daemon.
#import "H2ScreenBackend.h"
#import <dlfcn.h>
#import <mach/mach_time.h>
#import <mach-o/dyld.h>
#import <math.h>
#import <signal.h>
#import <spawn.h>
#import <sys/wait.h>
#import <unistd.h>

extern char **environ;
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

@interface H2ScreenBackend () {
    H2HIDClientRef _hidClient;
    pid_t _capturePID;
    NSLock *_captureLock;
    NSString *_framePath;
}
@end

@implementation H2ScreenBackend
+ (instancetype)shared { static H2ScreenBackend *value; static dispatch_once_t once; dispatch_once(&once, ^{ value = [self new]; }); return value; }

- (instancetype)init {
    if ((self = [super init])) {
        _captureLock = [NSLock new];
        _framePath = [NSTemporaryDirectory() stringByAppendingPathComponent:@"h2control-frame.jpg"];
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
    return @{ @"capture": @YES, @"tap": @(input), @"swipe": @(input), @"transport": @"webrtc+h264-websocket", @"port": @29482 };
}

static NSString *H2WorkerPath(void) {
    uint32_t size = 0;
    _NSGetExecutablePath(NULL, &size);
    NSMutableData *buffer = [NSMutableData dataWithLength:size + 1];
    if (_NSGetExecutablePath(buffer.mutableBytes, &size) == 0) {
        NSString *daemon = [NSString stringWithUTF8String:buffer.bytes];
        NSString *sibling = [[daemon stringByDeletingLastPathComponent] stringByAppendingPathComponent:@"H2ControlWorker"];
        if ([[NSFileManager defaultManager] isExecutableFileAtPath:sibling]) return sibling;
    }
    for (NSString *path in @[@"/basebin/H2ControlWorker", @"/var/jb/usr/libexec/H2ControlWorker", @"/usr/libexec/H2ControlWorker"]) {
        if ([[NSFileManager defaultManager] isExecutableFileAtPath:path]) return path;
    }
    return nil;
}

- (NSData *)captureJPEGWithQuality:(CGFloat)quality error:(NSString **)error {
    (void)quality;
    NSString *worker = H2WorkerPath();
    if (!worker) { if (error) *error = @"Không tìm thấy H2ControlWorker (IcliKit)."; return nil; }
    [_captureLock lock];
    int status = 0;
    BOOL running = _capturePID > 0 && waitpid(_capturePID, &status, WNOHANG) == 0;
    if (!running) {
        _capturePID = 0;
        [[NSFileManager defaultManager] removeItemAtPath:_framePath error:nil];
        const char *argv[] = { worker.fileSystemRepresentation, "screen", "stream", "--output",
            _framePath.fileSystemRepresentation, "--fps", "10", NULL };
        int spawnResult = posix_spawn(&_capturePID, argv[0], NULL, NULL, (char *const *)argv, environ);
        if (spawnResult != 0) {
            _capturePID = 0;
            [_captureLock unlock];
            if (error) *error = [NSString stringWithFormat:@"Không chạy được IcliKit stream worker (errno %d).", spawnResult];
            return nil;
        }
    }
    pid_t capturePID = _capturePID;
    [_captureLock unlock];

    NSData *jpeg = nil;
    for (NSUInteger attempt = 0; attempt < 50 && !jpeg.length; attempt++) {
        jpeg = [NSData dataWithContentsOfFile:_framePath];
        if (!jpeg.length) usleep(50000);
    }
    const uint8_t *bytes = jpeg.bytes;
    BOOL validJPEG = jpeg.length > 4 && bytes[0] == 0xff && bytes[1] == 0xd8;
    if (!validJPEG) {
        int workerStatus = 0;
        pid_t result = waitpid(capturePID, &workerStatus, WNOHANG);
        if (error) *error = result == 0
            ? @"IcliKit stream worker đang chạy nhưng chưa tạo được JPEG."
            : [NSString stringWithFormat:@"IcliKit stream worker đã dừng (status %d); daemon vẫn hoạt động.", workerStatus];
        return nil;
    }
    return jpeg;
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
    usleep(16000); // Reduced from 50ms to 16ms for more responsive input
    return [self dispatchX:x y:y phase:3];
}

static double easeInOutCubic(double t) {
    return t < 0.5 ? 4.0 * t * t * t : 1.0 - pow(-2.0 * t + 2.0, 3.0) / 2.0;
}

- (BOOL)swipeFromX:(double)sx y:(double)sy toX:(double)ex y:(double)ey duration:(double)duration {
    if (sx < 0 || sx > 1 || sy < 0 || sy > 1 || ex < 0 || ex > 1 || ey < 0 || ey > 1) return NO;
    duration = MAX(0.05, MIN(2, duration)); int steps = MAX(2, MIN(120, (int)(duration * 120))); // Increased from 60fps to 120fps
    if (![self dispatchX:sx y:sy phase:0]) return NO;
    for (int i = 1; i < steps; i++) {
        double t = (double)i / steps;
        double easedT = easeInOutCubic(t); // Apply easing for natural movement
        if (![self dispatchX:sx + (ex-sx)*easedT y:sy + (ey-sy)*easedT phase:1]) return NO;
        usleep((useconds_t)(duration * 1000000 / steps));
    }
    return [self dispatchX:ex y:ey phase:3];
}

- (BOOL)touchBeginAtX:(double)x y:(double)y touchID:(NSUInteger)touchID {
    if (!isfinite(x) || !isfinite(y) || x < 0 || x > 1 || y < 0 || y > 1 || touchID > 9) return NO;
    if (!_hidClient) return NO;
    uint32_t mask = H2Range | H2Touch;
    uint64_t timestamp = mach_absolute_time();
    H2HIDEventRef parent = HIDDigitizer(kCFAllocatorDefault, timestamp, 3, 0, 0, mask, 0, 0, 0, 0, 0, 0, YES, YES, 0);
    if (!parent) return NO;
    HIDSetInteger(parent, H2Integrated, 1);
    H2HIDEventRef finger = HIDFinger(kCFAllocatorDefault, timestamp, (uint32_t)touchID, 2, mask, x, y, 0, 0, 0, YES, YES, 0);
    if (finger) { HIDAppend(parent, finger, 0); CFRelease(finger); }
    HIDSetSender(parent, H2Sender); HIDDispatch(_hidClient, parent); CFRelease(parent);
    return YES;
}

- (BOOL)touchMoveToX:(double)x y:(double)y touchID:(NSUInteger)touchID {
    if (!isfinite(x) || !isfinite(y) || x < 0 || x > 1 || y < 0 || y > 1 || touchID > 9) return NO;
    if (!_hidClient) return NO;
    uint32_t mask = H2Position;
    uint64_t timestamp = mach_absolute_time();
    H2HIDEventRef parent = HIDDigitizer(kCFAllocatorDefault, timestamp, 3, 0, 0, mask, 0, 0, 0, 0, 0, 0, YES, YES, 0);
    if (!parent) return NO;
    HIDSetInteger(parent, H2Integrated, 1);
    H2HIDEventRef finger = HIDFinger(kCFAllocatorDefault, timestamp, (uint32_t)touchID, 2, mask, x, y, 0, 0, 0, YES, YES, 0);
    if (finger) { HIDAppend(parent, finger, 0); CFRelease(finger); }
    HIDSetSender(parent, H2Sender); HIDDispatch(_hidClient, parent); CFRelease(parent);
    return YES;
}

- (BOOL)touchEndAtX:(double)x y:(double)y touchID:(NSUInteger)touchID {
    if (!isfinite(x) || !isfinite(y) || x < 0 || x > 1 || y < 0 || y > 1 || touchID > 9) return NO;
    if (!_hidClient) return NO;
    uint32_t mask = H2Touch;
    uint64_t timestamp = mach_absolute_time();
    H2HIDEventRef parent = HIDDigitizer(kCFAllocatorDefault, timestamp, 3, 0, 0, mask, 0, 0, 0, 0, 0, 0, NO, NO, 0);
    if (!parent) return NO;
    HIDSetInteger(parent, H2Integrated, 1);
    H2HIDEventRef finger = HIDFinger(kCFAllocatorDefault, timestamp, (uint32_t)touchID, 2, mask, x, y, 0, 0, 0, NO, NO, 0);
    if (finger) { HIDAppend(parent, finger, 0); CFRelease(finger); }
    HIDSetSender(parent, H2Sender); HIDDispatch(_hidClient, parent); CFRelease(parent);
    return YES;
}

- (BOOL)multiTouchWithPoints:(NSArray<NSDictionary *> *)points phase:(NSUInteger)phase {
    if (!_hidClient || points.count == 0 || points.count > 10) return NO;
    uint32_t mask = phase == 0 ? (H2Range | H2Touch) : phase == 1 ? H2Position : H2Touch;
    Boolean active = phase != 3;
    uint64_t timestamp = mach_absolute_time();
    H2HIDEventRef parent = HIDDigitizer(kCFAllocatorDefault, timestamp, 3, 0, 0, mask, 0, 0, 0, 0, 0, 0, active, active, 0);
    if (!parent) return NO;
    HIDSetInteger(parent, H2Integrated, 1);

    for (NSDictionary *point in points) {
        double x = [point[@"x"] doubleValue];
        double y = [point[@"y"] doubleValue];
        NSUInteger touchID = [point[@"id"] unsignedIntegerValue];
        if (!isfinite(x) || !isfinite(y) || x < 0 || x > 1 || y < 0 || y > 1 || touchID > 9) continue;
        H2HIDEventRef finger = HIDFinger(kCFAllocatorDefault, timestamp, (uint32_t)touchID, 2, mask, x, y, 0, 0, 0, active, active, 0);
        if (finger) { HIDAppend(parent, finger, 0); CFRelease(finger); }
    }

    HIDSetSender(parent, H2Sender); HIDDispatch(_hidClient, parent); CFRelease(parent);
    return YES;
}

- (void)dealloc {
    if (_capturePID > 0) kill(_capturePID, SIGTERM);
    if (_hidClient) CFRelease((CFTypeRef)_hidClient);
}
@end
