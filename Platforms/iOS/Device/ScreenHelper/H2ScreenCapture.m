#import "H2ScreenCapture.h"
#import <CoreMedia/CoreMedia.h>
#import <CoreVideo/CoreVideo.h>
#import <IOSurface/IOSurfaceRef.h>
#import <QuartzCore/QuartzCore.h>
#import <UIKit/UIKit.h>
#import <VideoToolbox/VideoToolbox.h>
#import <arpa/inet.h>
#import <dlfcn.h>
#import <mach/mach_time.h>
#import <math.h>
#import <netinet/in.h>
#import <objc/message.h>
#import <sys/socket.h>
#import <unistd.h>

typedef void (*H2RenderDisplayFn)(mach_port_t, CFStringRef, void *, int32_t, int32_t);
typedef void *H2HIDClientRef;
typedef void *H2HIDEventRef;

static H2RenderDisplayFn H2RenderDisplay;
static H2HIDClientRef (*H2HIDCreate)(CFAllocatorRef);
static void (*H2HIDDispatch)(H2HIDClientRef, H2HIDEventRef);
static H2HIDEventRef (*H2HIDDigitizer)(CFAllocatorRef, uint64_t, uint32_t, uint32_t, uint32_t, uint32_t,
                                      uint32_t, double, double, double, double, double, Boolean, Boolean, uint32_t);
static H2HIDEventRef (*H2HIDFinger)(CFAllocatorRef, uint64_t, uint32_t, uint32_t, uint32_t,
                                   double, double, double, double, double, Boolean, Boolean, uint32_t);
static void (*H2HIDAppend)(H2HIDEventRef, H2HIDEventRef, uint32_t);
static void (*H2HIDSetInteger)(H2HIDEventRef, uint32_t, int64_t);
static void (*H2HIDSetSender)(H2HIDEventRef, uint64_t);

static const uint32_t H2DigitizerRange = 1u;
static const uint32_t H2DigitizerTouch = 2u;
static const uint32_t H2DigitizerPosition = 4u;
static const uint32_t H2DigitizerIdentity = 32u;
static const uint32_t H2DisplayIntegratedField = (11u << 16) | 25u;
static const uint64_t H2SenderID = 0x8000000817319372ULL;
static const uint32_t H2AnnexBStartCode = 0x01000000;
static const NSUInteger H2MaximumAccessUnitBytes = 8 * 1024 * 1024;

static void H2CompressionOutput(void *, void *, OSStatus, VTEncodeInfoFlags, CMSampleBufferRef);

static BOOL H2SendAll(int socketFD, const void *bytes, size_t length) {
    const uint8_t *cursor = bytes;
    while (length > 0) {
        ssize_t sent = send(socketFD, cursor, length, 0);
        if (sent <= 0) return NO;
        cursor += sent;
        length -= (size_t)sent;
    }
    return YES;
}

static NSString *H2DisplayName(void) {
    Class displayClass = NSClassFromString(@"CADisplay");
    if (!displayClass) return nil;
    id display = nil;
    SEL mainSelector = NSSelectorFromString(@"mainDisplay");
    if ([displayClass respondsToSelector:mainSelector])
        display = ((id (*)(id, SEL))objc_msgSend)(displayClass, mainSelector);
    if (!display) {
        SEL displaysSelector = NSSelectorFromString(@"displays");
        if ([displayClass respondsToSelector:displaysSelector]) {
            NSArray *displays = ((id (*)(id, SEL))objc_msgSend)(displayClass, displaysSelector);
            display = displays.firstObject;
        }
    }
    SEL nameSelector = NSSelectorFromString(@"name");
    if (display && [display respondsToSelector:nameSelector]) {
        id name = ((id (*)(id, SEL))objc_msgSend)(display, nameSelector);
        return [name isKindOfClass:NSString.class] && [name length] ? name : nil;
    }
    return nil;
}

@interface H2ScreenCapture () {
@public
    int _serverSocket;
    int _clientSocket;
    int _fps;
    size_t _width;
    size_t _height;
    dispatch_queue_t _queue;
    dispatch_source_t _timer;
    VTCompressionSessionRef _encoder;
    H2HIDClientRef _hidClient;
    NSString *_displayName;
}
@property (atomic, assign) BOOL capturing;
@end

@implementation H2ScreenCapture

+ (instancetype)sharedInstance {
    static H2ScreenCapture *instance;
    static dispatch_once_t onceToken;
    dispatch_once(&onceToken, ^{ instance = [[self alloc] init]; });
    return instance;
}

- (instancetype)init {
    if ((self = [super init])) {
        _serverSocket = -1;
        _clientSocket = -1;
        _queue = dispatch_queue_create("com.h2phone.screen", DISPATCH_QUEUE_SERIAL);
        signal(SIGPIPE, SIG_IGN);
        void *quartz = dlopen("/System/Library/Frameworks/QuartzCore.framework/QuartzCore", RTLD_NOW | RTLD_LOCAL);
        H2RenderDisplay = quartz ? dlsym(quartz, "CARenderServerRenderDisplay") : NULL;
        void *ioKit = dlopen("/System/Library/Frameworks/IOKit.framework/IOKit", RTLD_NOW | RTLD_LOCAL);
        H2HIDCreate = ioKit ? dlsym(ioKit, "IOHIDEventSystemClientCreate") : NULL;
        H2HIDDispatch = ioKit ? dlsym(ioKit, "IOHIDEventSystemClientDispatchEvent") : NULL;
        H2HIDDigitizer = ioKit ? dlsym(ioKit, "IOHIDEventCreateDigitizerEvent") : NULL;
        H2HIDFinger = ioKit ? dlsym(ioKit, "IOHIDEventCreateDigitizerFingerEvent") : NULL;
        H2HIDAppend = ioKit ? dlsym(ioKit, "IOHIDEventAppendEvent") : NULL;
        H2HIDSetInteger = ioKit ? dlsym(ioKit, "IOHIDEventSetIntegerValue") : NULL;
        H2HIDSetSender = ioKit ? dlsym(ioKit, "IOHIDEventSetSenderID") : NULL;
        if (H2HIDCreate && H2HIDDispatch && H2HIDDigitizer && H2HIDFinger && H2HIDAppend && H2HIDSetInteger && H2HIDSetSender)
            _hidClient = H2HIDCreate(kCFAllocatorDefault);
    }
    return self;
}

- (NSDictionary<NSString *, id> *)capabilities {
    NSString *displayName = H2DisplayName();
    BOOL capture = H2RenderDisplay && displayName.length > 0;
    BOOL hid = _hidClient != NULL;
    NSMutableDictionary *result = [@{ @"capture": @(capture), @"h264": @(capture),
                                      @"touch": @(hid), @"swipe": @(hid), @"text": @NO } mutableCopy];
    if (!capture) result[@"reason"] = H2RenderDisplay ? @"Không tìm thấy màn hình CoreAnimation đang hoạt động." : @"Thiếu CARenderServerRenderDisplay.";
    return result;
}

- (BOOL)startCaptureOnPort:(int)port fps:(int)fps {
    if (self.capturing || ![self.capabilities[@"capture"] boolValue]) return NO;
    _displayName = H2DisplayName();
    CGRect nativeBounds = UIScreen.mainScreen.nativeBounds;
    _width = (size_t)CGRectGetWidth(nativeBounds);
    _height = (size_t)CGRectGetHeight(nativeBounds);
    if (!_displayName.length || !_width || !_height || _width > 4096 || _height > 4096) return NO;
    _fps = MAX(1, MIN(fps, 30));
    _serverSocket = socket(AF_INET6, SOCK_STREAM, 0);
    if (_serverSocket < 0) return NO;
    int yes = 1, no = 0;
    setsockopt(_serverSocket, SOL_SOCKET, SO_REUSEADDR, &yes, sizeof(yes));
    setsockopt(_serverSocket, IPPROTO_IPV6, IPV6_V6ONLY, &no, sizeof(no));
    setsockopt(_serverSocket, SOL_SOCKET, SO_NOSIGPIPE, &yes, sizeof(yes));
    struct sockaddr_in6 address = {0};
    address.sin6_len = sizeof(address);
    address.sin6_family = AF_INET6;
    address.sin6_port = htons((uint16_t)port);
    address.sin6_addr = in6addr_any;
    if (bind(_serverSocket, (struct sockaddr *)&address, sizeof(address)) != 0 || listen(_serverSocket, 1) != 0) {
        close(_serverSocket); _serverSocket = -1; return NO;
    }
    self.capturing = YES;
    dispatch_async(_queue, ^{ [self acceptAndCapture]; });
    return YES;
}

- (void)acceptAndCapture {
    _clientSocket = accept(_serverSocket, NULL, NULL);
    if (_clientSocket < 0 || !self.capturing) { [self stopCapture]; return; }
    int yes = 1;
    setsockopt(_clientSocket, SOL_SOCKET, SO_NOSIGPIPE, &yes, sizeof(yes));
    OSStatus status = VTCompressionSessionCreate(kCFAllocatorDefault, (int32_t)_width, (int32_t)_height,
        kCMVideoCodecType_H264, NULL, NULL, NULL, H2CompressionOutput, (__bridge void *)self, &_encoder);
    if (status != noErr || !_encoder) { [self stopCapture]; return; }
    VTSessionSetProperty(_encoder, kVTCompressionPropertyKey_RealTime, kCFBooleanTrue);
    VTSessionSetProperty(_encoder, kVTCompressionPropertyKey_AllowFrameReordering, kCFBooleanFalse);
    VTSessionSetProperty(_encoder, kVTCompressionPropertyKey_ProfileLevel, kVTProfileLevel_H264_Baseline_AutoLevel);
    VTSessionSetProperty(_encoder, kVTCompressionPropertyKey_AverageBitRate, (__bridge CFTypeRef)@4000000);
    VTSessionSetProperty(_encoder, kVTCompressionPropertyKey_MaxKeyFrameInterval, (__bridge CFTypeRef)@(_fps * 2));
    VTCompressionSessionPrepareToEncodeFrames(_encoder);
    _timer = dispatch_source_create(DISPATCH_SOURCE_TYPE_TIMER, 0, 0, _queue);
    uint64_t interval = NSEC_PER_SEC / (uint64_t)_fps;
    dispatch_source_set_timer(_timer, DISPATCH_TIME_NOW, interval, interval / 8);
    __weak typeof(self) weakSelf = self;
    dispatch_source_set_event_handler(_timer, ^{ [weakSelf captureFrame]; });
    dispatch_resume(_timer);
}

- (void)captureFrame {
    if (!self.capturing || !_encoder || !_displayName.length) return;
    size_t rowBytes = IOSurfaceAlignProperty(kIOSurfaceBytesPerRow, _width * 4);
    size_t allocation = IOSurfaceAlignProperty(kIOSurfaceAllocSize, rowBytes * _height);
    IOSurfaceRef surface = IOSurfaceCreate((__bridge CFDictionaryRef)@{
        (__bridge NSString *)kIOSurfaceWidth: @(_width), (__bridge NSString *)kIOSurfaceHeight: @(_height),
        (__bridge NSString *)kIOSurfaceBytesPerElement: @4, (__bridge NSString *)kIOSurfaceBytesPerRow: @(rowBytes),
        (__bridge NSString *)kIOSurfacePixelFormat: @(0x42475241), (__bridge NSString *)kIOSurfaceAllocSize: @(allocation)
    });
    if (!surface) return;
    H2RenderDisplay(0, (__bridge CFStringRef)_displayName, surface, 0, 0);
    CVPixelBufferRef pixelBuffer = NULL;
    NSDictionary *attributes = @{ (__bridge NSString *)kCVPixelBufferIOSurfacePropertiesKey: @{} };
    CVReturn result = CVPixelBufferCreateWithIOSurface(kCFAllocatorDefault, surface, (__bridge CFDictionaryRef)attributes, &pixelBuffer);
    CFRelease(surface);
    if (result != kCVReturnSuccess || !pixelBuffer) return;
    CMTime timestamp = CMTimeMakeWithSeconds(CACurrentMediaTime(), 1000000);
    VTCompressionSessionEncodeFrame(_encoder, pixelBuffer, timestamp, kCMTimeInvalid, NULL, NULL, NULL);
    CVPixelBufferRelease(pixelBuffer);
}

- (void)sendDigitizerAtX:(double)x y:(double)y touching:(BOOL)touch mask:(uint32_t)mask {
    if (!_hidClient) return;
    uint64_t timestamp = mach_absolute_time();
    H2HIDEventRef hand = H2HIDDigitizer(kCFAllocatorDefault, timestamp, 1, 0, 0, mask, 0,
        x, y, 0, 0, 0, touch, touch, 0);
    if (!hand) return;
    H2HIDSetInteger(hand, H2DisplayIntegratedField, 1);
    H2HIDEventRef finger = H2HIDFinger(kCFAllocatorDefault, timestamp, 1, 2, mask,
        x, y, 0, 0, 0, touch, touch, 0);
    if (finger) {
        H2HIDSetInteger(finger, H2DisplayIntegratedField, 1);
        H2HIDAppend(hand, finger, 0);
        CFRelease(finger);
    }
    H2HIDSetSender(hand, H2SenderID);
    H2HIDDispatch(_hidClient, hand);
    CFRelease(hand);
}

- (BOOL)sendTouchEvent:(int)type x:(float)x y:(float)y {
    (void)type;
    if (!_hidClient || !isfinite(x) || !isfinite(y) || x < 0 || x > 1 || y < 0 || y > 1) return NO;
    [self sendDigitizerAtX:x y:y touching:YES mask:H2DigitizerTouch | H2DigitizerIdentity];
    usleep(40000);
    [self sendDigitizerAtX:x y:y touching:NO mask:H2DigitizerTouch | H2DigitizerIdentity];
    return YES;
}

- (BOOL)sendSwipeEvent:(float)startX startY:(float)startY endX:(float)endX endY:(float)endY duration:(float)duration {
    if (!_hidClient || !isfinite(startX) || !isfinite(startY) || !isfinite(endX) || !isfinite(endY)) return NO;
    if (startX < 0 || startX > 1 || startY < 0 || startY > 1 || endX < 0 || endX > 1 || endY < 0 || endY > 1) return NO;
    duration = MAX(0.05, MIN(duration, 3.0));
    int steps = MAX(2, MIN(60, (int)ceil(duration * 60.0)));
    [self sendDigitizerAtX:startX y:startY touching:YES mask:H2DigitizerTouch | H2DigitizerIdentity];
    for (int step = 1; step < steps; step++) {
        double progress = (double)step / steps;
        [self sendDigitizerAtX:startX + (endX - startX) * progress y:startY + (endY - startY) * progress
                       touching:YES mask:H2DigitizerPosition];
        usleep((useconds_t)(duration * 1000000.0 / steps));
    }
    [self sendDigitizerAtX:endX y:endY touching:NO mask:H2DigitizerTouch | H2DigitizerIdentity];
    return YES;
}

- (BOOL)sendTextInput:(NSString *)text { (void)text; return NO; }

- (void)stopCapture {
    self.capturing = NO;
    if (_timer) { dispatch_source_cancel(_timer); _timer = nil; }
    if (_encoder) { VTCompressionSessionCompleteFrames(_encoder, kCMTimeInvalid); VTCompressionSessionInvalidate(_encoder); CFRelease(_encoder); _encoder = NULL; }
    if (_clientSocket >= 0) { shutdown(_clientSocket, SHUT_RDWR); close(_clientSocket); _clientSocket = -1; }
    if (_serverSocket >= 0) { shutdown(_serverSocket, SHUT_RDWR); close(_serverSocket); _serverSocket = -1; }
}

- (BOOL)isCapturing { return self.capturing; }
- (void)dealloc { [self stopCapture]; if (_hidClient) CFRelease((CFTypeRef)_hidClient); }

@end

static void H2AppendNAL(NSMutableData *output, const uint8_t *bytes, size_t length) {
    [output appendBytes:&H2AnnexBStartCode length:sizeof(H2AnnexBStartCode)];
    [output appendBytes:bytes length:length];
}

static void H2CompressionOutput(void *context, void *source, OSStatus status, VTEncodeInfoFlags flags, CMSampleBufferRef sample) {
    (void)source; (void)flags;
    H2ScreenCapture *capture = (__bridge H2ScreenCapture *)context;
    if (status != noErr || !sample || !capture.capturing || capture->_clientSocket < 0 || !CMSampleBufferDataIsReady(sample)) return;
    BOOL keyframe = YES;
    CFArrayRef attachments = CMSampleBufferGetSampleAttachmentsArray(sample, false);
    if (attachments && CFArrayGetCount(attachments)) {
        CFDictionaryRef values = CFArrayGetValueAtIndex(attachments, 0);
        keyframe = !CFDictionaryContainsKey(values, kCMSampleAttachmentKey_NotSync);
    }
    NSMutableData *annexB = [NSMutableData data];
    if (keyframe) {
        CMFormatDescriptionRef format = CMSampleBufferGetFormatDescription(sample);
        for (size_t index = 0; index < 2; index++) {
            const uint8_t *parameter = NULL; size_t length = 0, count = 0; int headerLength = 0;
            if (CMVideoFormatDescriptionGetH264ParameterSetAtIndex(format, index, &parameter, &length, &count, &headerLength) == noErr && parameter && length)
                H2AppendNAL(annexB, parameter, length);
        }
    }
    CMBlockBufferRef block = CMSampleBufferGetDataBuffer(sample);
    size_t total = block ? CMBlockBufferGetDataLength(block) : 0;
    if (!block || !total || total > H2MaximumAccessUnitBytes) return;
    NSMutableData *avcc = [NSMutableData dataWithLength:total];
    if (CMBlockBufferCopyDataBytes(block, 0, total, avcc.mutableBytes) != kCMBlockBufferNoErr) return;
    const uint8_t *bytes = avcc.bytes;
    size_t offset = 0;
    while (offset + 4 <= total) {
        uint32_t nalLength = 0; memcpy(&nalLength, bytes + offset, 4); nalLength = ntohl(nalLength); offset += 4;
        if (!nalLength || offset + nalLength > total) return;
        H2AppendNAL(annexB, bytes + offset, nalLength); offset += nalLength;
    }
    if (offset != total || !annexB.length || annexB.length > H2MaximumAccessUnitBytes) return;
    uint32_t networkLength = htonl((uint32_t)annexB.length);
    if (!H2SendAll(capture->_clientSocket, &networkLength, sizeof(networkLength)) ||
        !H2SendAll(capture->_clientSocket, annexB.bytes, annexB.length)) {
        dispatch_async(capture->_queue, ^{ [capture stopCapture]; });
    }
}
