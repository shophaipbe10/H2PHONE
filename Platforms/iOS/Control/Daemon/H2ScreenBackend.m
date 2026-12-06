#import "H2ScreenBackend.h"
#import <CoreGraphics/CoreGraphics.h>
#import <CoreImage/CoreImage.h>
#import <ImageIO/ImageIO.h>
#import <QuartzCore/QuartzCore.h>
#import <UIKit/UIKit.h>
#import <dlfcn.h>
#import <mach/mach_time.h>
#import <math.h>
#import <objc/message.h>
#import <unistd.h>

typedef CFTypeRef H2IOSurfaceRef;
typedef H2IOSurfaceRef (*H2IOSurfaceCreateFn)(CFDictionaryRef);
typedef int32_t (*H2IOSurfaceLockFn)(H2IOSurfaceRef, uint32_t, uint32_t *);
typedef int32_t (*H2IOSurfaceUnlockFn)(H2IOSurfaceRef, uint32_t, uint32_t *);
typedef void *(*H2IOSurfaceGetBaseAddressFn)(H2IOSurfaceRef);
typedef size_t (*H2IOSurfaceGetBytesPerRowFn)(H2IOSurfaceRef);
typedef size_t (*H2IOSurfaceAlignPropertyFn)(CFStringRef, size_t);
typedef void (*H2RenderDisplayFn)(mach_port_t, CFStringRef, void *, int32_t, int32_t);
typedef UIImage *(*H2CreateScreenImageFn)(void);
typedef void *H2HIDClientRef;
typedef void *H2HIDEventRef;

static H2IOSurfaceCreateFn SurfaceCreate;
static H2IOSurfaceLockFn SurfaceLock;
static H2IOSurfaceUnlockFn SurfaceUnlock;
static H2IOSurfaceGetBaseAddressFn SurfaceBase;
static H2IOSurfaceGetBytesPerRowFn SurfaceRowBytes;
static H2IOSurfaceAlignPropertyFn SurfaceAlign;
static CFStringRef SurfaceWidthKey;
static CFStringRef SurfaceHeightKey;
static CFStringRef SurfaceBytesPerElementKey;
static CFStringRef SurfaceBytesPerRowKey;
static CFStringRef SurfacePixelFormatKey;
static CFStringRef SurfaceAllocSizeKey;
static CFStringRef SurfaceIsGlobalKey;
static H2RenderDisplayFn RenderDisplay;
static H2CreateScreenImageFn CreateScreenImage;
static H2HIDClientRef (*HIDCreate)(CFAllocatorRef);
static void (*HIDDispatch)(H2HIDClientRef, H2HIDEventRef);
static H2HIDEventRef (*HIDDigitizer)(CFAllocatorRef, uint64_t, uint32_t, uint32_t, uint32_t, uint32_t,
                                    uint32_t, double, double, double, double, double, Boolean, Boolean, uint32_t);
static H2HIDEventRef (*HIDFinger)(CFAllocatorRef, uint64_t, uint32_t, uint32_t, uint32_t,
                                 double, double, double, double, double, Boolean, Boolean, uint32_t);
static void (*HIDAppend)(H2HIDEventRef, H2HIDEventRef, uint32_t);
static void (*HIDSetInteger)(H2HIDEventRef, uint32_t, int64_t);
static void (*HIDSetSender)(H2HIDEventRef, uint64_t);

static const uint32_t DigitizerTouch = 2u;
static const uint32_t DigitizerPosition = 4u;
static const uint32_t DigitizerIdentity = 32u;
static const uint32_t DisplayIntegratedField = (11u << 16) | 25u;
static const uint64_t SenderID = 0x8000000817319372ULL;

static CFStringRef SurfaceKey(void *handle, const char *symbol) {
    CFStringRef *value = handle ? dlsym(handle, symbol) : NULL;
    return value ? *value : NULL;
}

static NSString *DisplayName(void) {
    Class displayClass = NSClassFromString(@"CADisplay");
    SEL mainSelector = NSSelectorFromString(@"mainDisplay");
    id display = [displayClass respondsToSelector:mainSelector]
        ? ((id (*)(id, SEL))objc_msgSend)(displayClass, mainSelector) : nil;
    SEL nameSelector = NSSelectorFromString(@"name");
    id name = display && [display respondsToSelector:nameSelector]
        ? ((id (*)(id, SEL))objc_msgSend)(display, nameSelector) : nil;
    return [name isKindOfClass:NSString.class] ? name : nil;
}

static CGImageRef CopyImageToCPU(CGImageRef source) {
    if (!source) return NULL;
    CGDataProviderRef sourceProvider = CGImageGetDataProvider(source);
    CFDataRef pixels = sourceProvider ? CGDataProviderCopyData(sourceProvider) : NULL;
    if (!pixels || CFDataGetLength(pixels) == 0) {
        if (pixels) CFRelease(pixels);
        return NULL;
    }
    CGDataProviderRef provider = CGDataProviderCreateWithCFData(pixels);
    CGColorSpaceRef colorSpace = CGImageGetColorSpace(source);
    CGImageRef copy = provider && colorSpace ? CGImageCreate(
        CGImageGetWidth(source), CGImageGetHeight(source),
        CGImageGetBitsPerComponent(source), CGImageGetBitsPerPixel(source),
        CGImageGetBytesPerRow(source), colorSpace, CGImageGetBitmapInfo(source),
        provider, CGImageGetDecode(source), CGImageGetShouldInterpolate(source),
        CGImageGetRenderingIntent(source)) : NULL;
    if (provider) CGDataProviderRelease(provider);
    CFRelease(pixels);
    return copy;
}

@interface H2ScreenBackend () { H2HIDClientRef _hidClient; }
@end

@implementation H2ScreenBackend

+ (instancetype)shared {
    static H2ScreenBackend *backend;
    static dispatch_once_t once;
    dispatch_once(&once, ^{ backend = [[self alloc] init]; });
    return backend;
}

- (instancetype)init {
    if ((self = [super init])) {
        void *surface = dlopen("/System/Library/Frameworks/IOSurface.framework/IOSurface", RTLD_NOW | RTLD_LOCAL);
        SurfaceCreate = surface ? dlsym(surface, "IOSurfaceCreate") : NULL;
        SurfaceLock = surface ? dlsym(surface, "IOSurfaceLock") : NULL;
        SurfaceUnlock = surface ? dlsym(surface, "IOSurfaceUnlock") : NULL;
        SurfaceBase = surface ? dlsym(surface, "IOSurfaceGetBaseAddress") : NULL;
        SurfaceRowBytes = surface ? dlsym(surface, "IOSurfaceGetBytesPerRow") : NULL;
        SurfaceAlign = surface ? dlsym(surface, "IOSurfaceAlignProperty") : NULL;
        SurfaceWidthKey = SurfaceKey(surface, "kIOSurfaceWidth");
        SurfaceHeightKey = SurfaceKey(surface, "kIOSurfaceHeight");
        SurfaceBytesPerElementKey = SurfaceKey(surface, "kIOSurfaceBytesPerElement");
        SurfaceBytesPerRowKey = SurfaceKey(surface, "kIOSurfaceBytesPerRow");
        SurfacePixelFormatKey = SurfaceKey(surface, "kIOSurfacePixelFormat");
        SurfaceAllocSizeKey = SurfaceKey(surface, "kIOSurfaceAllocSize");
        SurfaceIsGlobalKey = SurfaceKey(surface, "kIOSurfaceIsGlobal");
        void *quartz = dlopen("/System/Library/Frameworks/QuartzCore.framework/QuartzCore", RTLD_NOW | RTLD_LOCAL);
        RenderDisplay = quartz ? dlsym(quartz, "CARenderServerRenderDisplay") : NULL;
        void *uiKitCore = dlopen("/System/Library/PrivateFrameworks/UIKitCore.framework/UIKitCore", RTLD_NOW | RTLD_LOCAL);
        CreateScreenImage = uiKitCore ? dlsym(uiKitCore, "_UICreateScreenUIImage") : NULL;
        if (!CreateScreenImage) CreateScreenImage = dlsym(RTLD_DEFAULT, "_UICreateScreenUIImage");
        void *ioKit = dlopen("/System/Library/Frameworks/IOKit.framework/IOKit", RTLD_NOW | RTLD_LOCAL);
        HIDCreate = ioKit ? dlsym(ioKit, "IOHIDEventSystemClientCreate") : NULL;
        HIDDispatch = ioKit ? dlsym(ioKit, "IOHIDEventSystemClientDispatchEvent") : NULL;
        HIDDigitizer = ioKit ? dlsym(ioKit, "IOHIDEventCreateDigitizerEvent") : NULL;
        HIDFinger = ioKit ? dlsym(ioKit, "IOHIDEventCreateDigitizerFingerEvent") : NULL;
        HIDAppend = ioKit ? dlsym(ioKit, "IOHIDEventAppendEvent") : NULL;
        HIDSetInteger = ioKit ? dlsym(ioKit, "IOHIDEventSetIntegerValue") : NULL;
        HIDSetSender = ioKit ? dlsym(ioKit, "IOHIDEventSetSenderID") : NULL;
        if (HIDCreate && HIDDispatch && HIDDigitizer && HIDFinger && HIDAppend && HIDSetInteger && HIDSetSender)
            _hidClient = HIDCreate(kCFAllocatorDefault);
    }
    return self;
}

- (BOOL)canCapture {
    BOOL renderServerAvailable = SurfaceCreate && SurfaceLock && SurfaceUnlock && SurfaceBase && SurfaceRowBytes && SurfaceAlign &&
        SurfaceWidthKey && SurfaceHeightKey && SurfaceBytesPerElementKey && SurfaceBytesPerRowKey &&
        SurfacePixelFormatKey && SurfaceAllocSizeKey && RenderDisplay && DisplayName().length;
    return CreateScreenImage != NULL || renderServerAvailable;
}

- (NSDictionary<NSString *,id> *)capabilities {
    BOOL capture = [self canCapture];
    BOOL input = _hidClient != NULL;
    return @{ @"capture": @(capture), @"tap": @(input), @"swipe": @(input),
              @"transport": @"jpeg-http", @"port": @29482 };
}

- (NSData *)captureJPEGWithQuality:(CGFloat)quality error:(NSString **)error {
    if (!NSThread.isMainThread) {
        __block NSData *result = nil;
        __block NSString *mainError = nil;
        dispatch_sync(dispatch_get_main_queue(), ^{
            NSString *blockError = nil;
            result = [self captureJPEGWithQuality:quality error:&blockError];
            mainError = blockError;
        });
        if (!result && error) *error = mainError;
        return result;
    }
    if (![self canCapture]) { if (error) *error = @"Backend chụp màn hình không khả dụng."; return nil; }
    if (CreateScreenImage) {
        UIImage *screenImage = CreateScreenImage();
        if (screenImage) {
            CGImageRef cgImage = screenImage.CGImage;
            CGImageRef renderedImage = NULL;
            if (!cgImage && screenImage.CIImage) {
                CIContext *context = [CIContext contextWithOptions:nil];
                renderedImage = [context createCGImage:screenImage.CIImage fromRect:screenImage.CIImage.extent];
                cgImage = renderedImage;
            }
            CGImageRef cpuImage = CopyImageToCPU(cgImage);
            NSMutableData *jpeg = cpuImage ? [NSMutableData data] : nil;
            CGImageDestinationRef destination = jpeg ? CGImageDestinationCreateWithData(
                (__bridge CFMutableDataRef)jpeg, CFSTR("public.jpeg"), 1, NULL) : NULL;
            if (destination) {
                NSDictionary *options = @{
                    (__bridge NSString *)kCGImageDestinationLossyCompressionQuality:
                        @(MIN(1, MAX(0.2, quality)))
                };
                CGImageDestinationAddImage(destination, cpuImage, (__bridge CFDictionaryRef)options);
                if (!CGImageDestinationFinalize(destination)) [jpeg setLength:0];
                CFRelease(destination);
            }
            if (jpeg.length) {
                NSLog(@"H2Control capture: UIKit screenshot ok (%zux%zu)",
                    CGImageGetWidth(cpuImage), CGImageGetHeight(cpuImage));
                CGImageRelease(cpuImage);
                if (renderedImage) CGImageRelease(renderedImage);
                return jpeg;
            }
            NSString *detail = [NSString stringWithFormat:
                @"UIKit có ảnh nhưng không sao chép/mã hóa được JPEG (size=%.0fx%.0f scale=%.1f cg=%@ ci=%@ cpu=%@).",
                screenImage.size.width, screenImage.size.height, screenImage.scale,
                screenImage.CGImage ? @"yes" : @"no",
                screenImage.CIImage ? @"yes" : @"no", cpuImage ? @"yes" : @"no"];
            if (cpuImage) CGImageRelease(cpuImage);
            if (renderedImage) CGImageRelease(renderedImage);
            NSLog(@"H2Control capture: %@", detail);
            if (error) *error = detail;
            return nil;
        }
        // Do not fall through to CARenderServerRenderDisplay on physical iOS:
        // it terminates this RootHide daemon instead of returning an error.
        NSLog(@"H2Control capture: _UICreateScreenUIImage returned nil");
        if (error) *error = @"UIKit chưa lấy được ảnh màn hình; daemon vẫn hoạt động.";
        return nil;
    }
    CGRect bounds = UIScreen.mainScreen.nativeBounds;
    size_t width = (size_t)CGRectGetWidth(bounds), height = (size_t)CGRectGetHeight(bounds);
    if (!width || !height || width > 4096 || height > 4096) { if (error) *error = @"Kích thước màn hình không hợp lệ."; return nil; }
    size_t rowBytes = SurfaceAlign(SurfaceBytesPerRowKey, width * 4);
    size_t allocation = SurfaceAlign(SurfaceAllocSizeKey, rowBytes * height);
    NSDictionary *properties = @{
        (__bridge NSString *)SurfaceWidthKey: @(width),
        (__bridge NSString *)SurfaceHeightKey: @(height),
        (__bridge NSString *)SurfaceBytesPerElementKey: @4,
        (__bridge NSString *)SurfaceBytesPerRowKey: @(rowBytes),
        (__bridge NSString *)SurfacePixelFormatKey: @(0x42475241),
        (__bridge NSString *)SurfaceAllocSizeKey: @(allocation)
    };
    H2IOSurfaceRef surface = SurfaceCreate((__bridge CFDictionaryRef)properties);
    NSString *surfaceMode = @"standard";
    if (!surface) {
        // Some iOS 16 builds calculate allocation internally more reliably than when
        // kIOSurfaceAllocSize is supplied by a third-party daemon.
        NSDictionary *minimal = @{
            (__bridge NSString *)SurfaceWidthKey: @(width),
            (__bridge NSString *)SurfaceHeightKey: @(height),
            (__bridge NSString *)SurfaceBytesPerElementKey: @4,
            (__bridge NSString *)SurfaceBytesPerRowKey: @(rowBytes),
            (__bridge NSString *)SurfacePixelFormatKey: @(0x42475241)
        };
        surface = SurfaceCreate((__bridge CFDictionaryRef)minimal);
        surfaceMode = @"minimal";
    }
    if (!surface && SurfaceIsGlobalKey) {
        // Kept as the final compatibility attempt because global surfaces can require
        // an additional entitlement on newer iOS versions.
        NSMutableDictionary *global = [properties mutableCopy];
        global[(__bridge NSString *)SurfaceIsGlobalKey] = @YES;
        surface = SurfaceCreate((__bridge CFDictionaryRef)global);
        surfaceMode = @"global";
    }
    if (!surface) {
        NSString *detail = [NSString stringWithFormat:@"IOSurfaceCreate thất bại sau standard/minimal/global (%zux%zu, row=%zu, alloc=%zu).", width, height, rowBytes, allocation];
        NSLog(@"H2Control capture: %@", detail);
        if (error) *error = detail;
        return nil;
    }
    NSLog(@"H2Control capture: IOSurface %@ ok (%zux%zu row=%zu alloc=%zu)", surfaceMode, width, height, rowBytes, allocation);
    // IcliKit uses the stable render-server display identifier. CADisplay's
    // localized/runtime name is only useful for capability discovery.
    RenderDisplay(0, CFSTR("LCD"), (void *)surface, 0, 0);
    SurfaceLock(surface, 1, NULL);
    void *bytes = SurfaceBase(surface);
    size_t stride = SurfaceRowBytes(surface);
    CGColorSpaceRef colorSpace = CGColorSpaceCreateDeviceRGB();
    CGContextRef context = bytes ? CGBitmapContextCreate(bytes, width, height, 8, stride, colorSpace,
        kCGBitmapByteOrder32Little | kCGImageAlphaPremultipliedFirst) : NULL;
    CGImageRef image = context ? CGBitmapContextCreateImage(context) : NULL;
    NSData *jpeg = image ? UIImageJPEGRepresentation([UIImage imageWithCGImage:image], MIN(1, MAX(0.2, quality))) : nil;
    if (image) CGImageRelease(image);
    if (context) CGContextRelease(context);
    CGColorSpaceRelease(colorSpace);
    SurfaceUnlock(surface, 1, NULL);
    CFRelease(surface);
    if (!jpeg) {
        NSLog(@"H2Control capture: JPEG encoding failed (base=%p stride=%zu)", bytes, stride);
        if (error) *error = @"Không mã hóa được ảnh JPEG.";
    }
    return jpeg;
}

- (void)digitizerX:(double)x y:(double)y touching:(BOOL)touch mask:(uint32_t)mask {
    uint64_t timestamp = mach_absolute_time();
    H2HIDEventRef hand = HIDDigitizer(kCFAllocatorDefault, timestamp, 1, 0, 0, mask, 0, x, y, 0, 0, 0, touch, touch, 0);
    if (!hand) return;
    HIDSetInteger(hand, DisplayIntegratedField, 1);
    H2HIDEventRef finger = HIDFinger(kCFAllocatorDefault, timestamp, 1, 2, mask, x, y, 0, 0, 0, touch, touch, 0);
    if (finger) { HIDSetInteger(finger, DisplayIntegratedField, 1); HIDAppend(hand, finger, 0); CFRelease(finger); }
    HIDSetSender(hand, SenderID); HIDDispatch(_hidClient, hand); CFRelease(hand);
}

- (BOOL)tapAtX:(double)x y:(double)y {
    if (!_hidClient || !isfinite(x) || !isfinite(y) || x < 0 || x > 1 || y < 0 || y > 1) return NO;
    [self digitizerX:x y:y touching:YES mask:DigitizerTouch | DigitizerIdentity];
    usleep(40000);
    [self digitizerX:x y:y touching:NO mask:DigitizerTouch | DigitizerIdentity];
    return YES;
}

- (BOOL)swipeFromX:(double)sx y:(double)sy toX:(double)ex y:(double)ey duration:(double)duration {
    if (!_hidClient || sx < 0 || sx > 1 || sy < 0 || sy > 1 || ex < 0 || ex > 1 || ey < 0 || ey > 1) return NO;
    duration = MAX(0.05, MIN(2, duration)); int steps = MAX(2, MIN(60, (int)(duration * 60)));
    [self digitizerX:sx y:sy touching:YES mask:DigitizerTouch | DigitizerIdentity];
    for (int i = 1; i < steps; i++) { double p = (double)i / steps; [self digitizerX:sx + (ex-sx)*p y:sy + (ey-sy)*p touching:YES mask:DigitizerPosition]; usleep((useconds_t)(duration * 1000000 / steps)); }
    [self digitizerX:ex y:ey touching:NO mask:DigitizerTouch | DigitizerIdentity];
    return YES;
}

- (void)dealloc { if (_hidClient) CFRelease((CFTypeRef)_hidClient); }
@end
