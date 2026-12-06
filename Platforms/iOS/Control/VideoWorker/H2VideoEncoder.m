#import "H2VideoEncoder.h"
#import "H2VideoProtocol.h"
#import <UIKit/UIKit.h>
#import <VideoToolbox/VideoToolbox.h>
#import <mach/mach_time.h>
#import <unistd.h>

OBJC_EXTERN UIImage *_UICreateScreenUIImage(void) NS_RETURNS_RETAINED;

@interface H2VideoEncoder () {
@public
    NSString *_path;
    NSInteger _fps, _bitrate;
    uint32_t _width, _height;
    VTCompressionSessionRef _session;
    uint64_t _sequence;
    NSData *_configuration;
    BOOL _callbackFailed;
}
@end

static void H2EncodedFrame(void *refcon, void *source, OSStatus status,
    VTEncodeInfoFlags flags, CMSampleBufferRef sample) {
    (void)source; (void)flags;
    H2VideoEncoder *self = (__bridge H2VideoEncoder *)refcon;
    if (status != noErr || !sample || !CMSampleBufferDataIsReady(sample)) { self->_callbackFailed = YES; return; }
    BOOL key = YES;
    CFArrayRef attachments = CMSampleBufferGetSampleAttachmentsArray(sample, false);
    if (attachments && CFArrayGetCount(attachments)) {
        CFDictionaryRef values = CFArrayGetValueAtIndex(attachments, 0);
        key = !CFDictionaryContainsKey(values, kCMSampleAttachmentKey_NotSync);
    }
    CMFormatDescriptionRef format = CMSampleBufferGetFormatDescription(sample);
    if (key && format) {
        CFDictionaryRef extensions = CMFormatDescriptionGetExtensions(format);
        CFDictionaryRef atoms = extensions ? (CFDictionaryRef)CFDictionaryGetValue(extensions, kCMFormatDescriptionExtension_SampleDescriptionExtensionAtoms) : NULL;
        CFDataRef avcC = atoms ? (CFDataRef)CFDictionaryGetValue(atoms, CFSTR("avcC")) : NULL;
        if (avcC) self->_configuration = [(__bridge NSData *)avcC copy];
    }
    CMBlockBufferRef block = CMSampleBufferGetDataBuffer(sample);
    size_t length = block ? CMBlockBufferGetDataLength(block) : 0;
    NSMutableData *payload = [NSMutableData dataWithLength:length];
    if (!length || CMBlockBufferCopyDataBytes(block, 0, length, payload.mutableBytes) != kCMBlockBufferNoErr) { self->_callbackFailed = YES; return; }
    NSData *configuration = key ? self->_configuration : nil;
    H2VideoFrameHeader header = { H2VideoFrameMagic, 1, key ? H2VideoFrameKey : 0,
        self->_width, self->_height,
        ++self->_sequence, (uint64_t)(CFAbsoluteTimeGetCurrent() * 1000000),
        (uint32_t)configuration.length, (uint32_t)payload.length };
    NSMutableData *frame = [NSMutableData dataWithBytes:&header length:sizeof(header)];
    if (configuration.length) [frame appendData:configuration];
    [frame appendData:payload];
    if (![frame writeToFile:self->_path atomically:YES]) self->_callbackFailed = YES;
}

@implementation H2VideoEncoder
- (instancetype)initWithOutputPath:(NSString *)path framesPerSecond:(NSInteger)fps bitrate:(NSInteger)bitrate {
    if ((self = [super init])) { _path = [path copy]; _fps = fps; _bitrate = bitrate; }
    return self;
}

- (BOOL)openForWidth:(int)width height:(int)height error:(NSString **)error {
    _width = (uint32_t)width; _height = (uint32_t)height;
    OSStatus status = VTCompressionSessionCreate(NULL, width, height, kCMVideoCodecType_H264,
        NULL, NULL, NULL, H2EncodedFrame, (__bridge void *)self, &_session);
    if (status != noErr || !_session) { if (error) *error = [NSString stringWithFormat:@"VTCompressionSessionCreate: %d", (int)status]; return NO; }
    VTSessionSetProperty(_session, kVTCompressionPropertyKey_RealTime, kCFBooleanTrue);
    VTSessionSetProperty(_session, kVTCompressionPropertyKey_AllowFrameReordering, kCFBooleanFalse);
    VTSessionSetProperty(_session, kVTCompressionPropertyKey_ProfileLevel, kVTProfileLevel_H264_Main_AutoLevel);
    VTSessionSetProperty(_session, kVTCompressionPropertyKey_ExpectedFrameRate, (__bridge CFNumberRef)@(_fps));
    VTSessionSetProperty(_session, kVTCompressionPropertyKey_AverageBitRate, (__bridge CFNumberRef)@(_bitrate));
    VTSessionSetProperty(_session, kVTCompressionPropertyKey_MaxKeyFrameInterval, (__bridge CFNumberRef)@(_fps * 2));
    return VTCompressionSessionPrepareToEncodeFrames(_session) == noErr;
}

- (CVPixelBufferRef)pixelBufferFromImage:(CGImageRef)image {
    NSDictionary *attrs = @{ (__bridge NSString *)kCVPixelBufferIOSurfacePropertiesKey: @{} };
    CVPixelBufferRef buffer = NULL;
    if (CVPixelBufferCreate(NULL, CGImageGetWidth(image), CGImageGetHeight(image), kCVPixelFormatType_32BGRA,
        (__bridge CFDictionaryRef)attrs, &buffer) != kCVReturnSuccess) return NULL;
    CVPixelBufferLockBaseAddress(buffer, 0);
    CGColorSpaceRef color = CGColorSpaceCreateDeviceRGB();
    CGContextRef context = CGBitmapContextCreate(CVPixelBufferGetBaseAddress(buffer), CVPixelBufferGetWidth(buffer),
        CVPixelBufferGetHeight(buffer), 8, CVPixelBufferGetBytesPerRow(buffer), color,
        kCGBitmapByteOrder32Little | kCGImageAlphaPremultipliedFirst);
    if (context) { CGContextDrawImage(context, CGRectMake(0, 0, CVPixelBufferGetWidth(buffer), CVPixelBufferGetHeight(buffer)), image); CGContextRelease(context); }
    CGColorSpaceRelease(color); CVPixelBufferUnlockBaseAddress(buffer, 0); return buffer;
}

- (BOOL)runWithError:(NSString **)error {
    pid_t originalParent = getppid();
    UIImage *first = _UICreateScreenUIImage();
    if (!first.CGImage || ![self openForWidth:(int)CGImageGetWidth(first.CGImage) height:(int)CGImageGetHeight(first.CGImage) error:error]) return NO;
    uint64_t index = 0;
    while (!_callbackFailed && getppid() == originalParent) {
        @autoreleasepool {
            CFTimeInterval began = CFAbsoluteTimeGetCurrent(); UIImage *image = _UICreateScreenUIImage();
            CVPixelBufferRef pixel = image.CGImage ? [self pixelBufferFromImage:image.CGImage] : NULL;
            if (pixel) { CMTime pts = CMTimeMake((int64_t)index++, (int32_t)_fps); VTCompressionSessionEncodeFrame(_session, pixel, pts, kCMTimeInvalid, NULL, NULL, NULL); CFRelease(pixel); }
            CFTimeInterval remain = 1.0 / _fps - (CFAbsoluteTimeGetCurrent() - began); if (remain > 0) usleep((useconds_t)(remain * 1000000));
        }
    }
    if (error) *error = @"VideoToolbox callback failed"; return NO;
}
- (void)dealloc { if (_session) { VTCompressionSessionCompleteFrames(_session, kCMTimeInvalid); VTCompressionSessionInvalidate(_session); CFRelease(_session); } }
@end
