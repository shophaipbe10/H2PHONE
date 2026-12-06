#import "H2WebRTCService.h"
#import <QuartzCore/QuartzCore.h>
#import <UIKit/UIKit.h>
#import <WebRTC/WebRTC.h>
#import <stdatomic.h>
#import <unistd.h>

OBJC_EXTERN UIImage *_UICreateScreenUIImage(void) NS_RETURNS_RETAINED;

@class H2WebRTCPeer;
typedef void (^H2PeerStateHandler)(H2WebRTCPeer *peer, RTCPeerConnectionState state);

@interface H2WebRTCPeer : NSObject <RTCPeerConnectionDelegate>
@property(nonatomic, strong) RTCPeerConnection *connection;
@property(nonatomic, strong) dispatch_semaphore_t iceComplete;
@property(nonatomic, copy) H2PeerStateHandler stateHandler;
@end

@implementation H2WebRTCPeer
- (void)peerConnection:(RTCPeerConnection *)peerConnection didChangeSignalingState:(RTCSignalingState)stateChanged {}
- (void)peerConnection:(RTCPeerConnection *)peerConnection didAddStream:(RTCMediaStream *)stream {}
- (void)peerConnection:(RTCPeerConnection *)peerConnection didRemoveStream:(RTCMediaStream *)stream {}
- (void)peerConnectionShouldNegotiate:(RTCPeerConnection *)peerConnection {}
- (void)peerConnection:(RTCPeerConnection *)peerConnection didChangeIceConnectionState:(RTCIceConnectionState)newState {}
- (void)peerConnection:(RTCPeerConnection *)peerConnection didChangeIceGatheringState:(RTCIceGatheringState)newState {
    if (newState == RTCIceGatheringStateComplete) dispatch_semaphore_signal(self.iceComplete);
}
- (void)peerConnection:(RTCPeerConnection *)peerConnection didGenerateIceCandidate:(RTCIceCandidate *)candidate {}
- (void)peerConnection:(RTCPeerConnection *)peerConnection didRemoveIceCandidates:(NSArray<RTCIceCandidate *> *)candidates {}
- (void)peerConnection:(RTCPeerConnection *)peerConnection didOpenDataChannel:(RTCDataChannel *)dataChannel {}
- (void)peerConnection:(RTCPeerConnection *)peerConnection didChangeConnectionState:(RTCPeerConnectionState)newState {
    if (self.stateHandler) self.stateHandler(self, newState);
}
@end

@interface H2WebRTCService () {
    RTCPeerConnectionFactory *_factory;
    RTCVideoSource *_source;
    RTCVideoTrack *_track;
    RTCVideoCapturer *_capturer;
    NSMutableSet<H2WebRTCPeer *> *_peers;
    dispatch_queue_t _captureQueue;
    CVPixelBufferPoolRef _pixelBufferPool;
    size_t _poolWidth;
    size_t _poolHeight;
    _Atomic BOOL _capturing;
}
@end

@implementation H2WebRTCService

+ (instancetype)shared {
    static H2WebRTCService *value;
    static dispatch_once_t onceToken;
    dispatch_once(&onceToken, ^{ value = [self new]; });
    return value;
}

- (instancetype)init {
    if ((self = [super init])) {
        if (!RTCInitializeSSL()) return nil;
        _factory = [RTCPeerConnectionFactory new];
        _source = [_factory videoSourceForScreenCast:YES];
        _capturer = [[RTCVideoCapturer alloc] initWithDelegate:_source];
        _track = [_factory videoTrackWithSource:_source trackId:@"h2-screen"];
        _peers = [NSMutableSet set];
        _captureQueue = dispatch_queue_create("com.h2phone.control.webrtc.capture", DISPATCH_QUEUE_SERIAL);
    }
    return self;
}

- (CVPixelBufferRef)pixelBufferWithWidth:(size_t)width height:(size_t)height {
    if (!_pixelBufferPool || width != _poolWidth || height != _poolHeight) {
        if (_pixelBufferPool) CVPixelBufferPoolRelease(_pixelBufferPool);
        _pixelBufferPool = NULL;
        _poolWidth = width;
        _poolHeight = height;
        [_source adaptOutputFormatToWidth:(int)width height:(int)height fps:30];
        NSDictionary *poolAttributes = @{ (__bridge NSString *)kCVPixelBufferPoolMinimumBufferCountKey: @3 };
        NSDictionary *bufferAttributes = @{
            (__bridge NSString *)kCVPixelBufferPixelFormatTypeKey: @(kCVPixelFormatType_32BGRA),
            (__bridge NSString *)kCVPixelBufferWidthKey: @(width),
            (__bridge NSString *)kCVPixelBufferHeightKey: @(height),
            (__bridge NSString *)kCVPixelBufferIOSurfacePropertiesKey: @{}
        };
        CVReturn result = CVPixelBufferPoolCreate(kCFAllocatorDefault,
                                                   (__bridge CFDictionaryRef)poolAttributes,
                                                   (__bridge CFDictionaryRef)bufferAttributes,
                                                   &_pixelBufferPool);
        if (result != kCVReturnSuccess) return NULL;
    }
    CVPixelBufferRef buffer = NULL;
    return CVPixelBufferPoolCreatePixelBuffer(kCFAllocatorDefault, _pixelBufferPool, &buffer) == kCVReturnSuccess ? buffer : NULL;
}

- (CVPixelBufferRef)bufferForImage:(CGImageRef)image {
    size_t sourceWidth = CGImageGetWidth(image);
    size_t sourceHeight = CGImageGetHeight(image);
    CGFloat scale = MIN(1.0, 1280.0 / MAX(sourceWidth, sourceHeight));
    size_t width = MAX(2, ((size_t)(sourceWidth * scale)) & ~1);
    size_t height = MAX(2, ((size_t)(sourceHeight * scale)) & ~1);
    CVPixelBufferRef buffer = [self pixelBufferWithWidth:width height:height];
    if (!buffer) return NULL;

    CVPixelBufferLockBaseAddress(buffer, 0);
    CGColorSpaceRef colorSpace = CGColorSpaceCreateDeviceRGB();
    CGContextRef context = CGBitmapContextCreate(CVPixelBufferGetBaseAddress(buffer), width, height, 8,
                                                 CVPixelBufferGetBytesPerRow(buffer), colorSpace,
                                                 kCGBitmapByteOrder32Little | kCGImageAlphaPremultipliedFirst);
    if (context) {
        CGContextDrawImage(context, CGRectMake(0, 0, width, height), image);
        CGContextRelease(context);
    }
    CGColorSpaceRelease(colorSpace);
    CVPixelBufferUnlockBaseAddress(buffer, 0);
    if (!context) {
        CVPixelBufferRelease(buffer);
        return NULL;
    }
    return buffer;
}

- (void)startCaptureIfNeeded {
    if (atomic_exchange(&_capturing, YES)) return;
    dispatch_async(_captureQueue, ^{
        while (atomic_load(&self->_capturing)) {
            @autoreleasepool {
                CFTimeInterval started = CACurrentMediaTime();
                UIImage *image = _UICreateScreenUIImage();
                CVPixelBufferRef pixelBuffer = image.CGImage ? [self bufferForImage:image.CGImage] : NULL;
                if (pixelBuffer) {
                    RTCCVPixelBuffer *rtcBuffer = [[RTCCVPixelBuffer alloc] initWithPixelBuffer:pixelBuffer];
                    RTCVideoFrame *frame = [[RTCVideoFrame alloc] initWithBuffer:rtcBuffer
                                                                        rotation:RTCVideoRotation_0
                                                                     timeStampNs:(int64_t)(started * 1000000000.0)];
                    [self->_source capturer:self->_capturer didCaptureVideoFrame:frame];
                    CVPixelBufferRelease(pixelBuffer);
                }
                CFTimeInterval remaining = (1.0 / 30.0) - (CACurrentMediaTime() - started);
                if (remaining > 0) usleep((useconds_t)(remaining * 1000000.0));
            }
        }
    });
}

- (void)removePeer:(H2WebRTCPeer *)peer {
    BOOL shouldStop = NO;
    @synchronized (_peers) {
        if (![_peers containsObject:peer]) return;
        [_peers removeObject:peer];
        shouldStop = _peers.count == 0;
    }
    peer.stateHandler = nil;
    [peer.connection close];
    if (shouldStop) atomic_store(&_capturing, NO);
}

- (NSString *)answerForOffer:(NSString *)offer error:(NSString **)error {
    if (!_factory || !_track) {
        if (error) *error = @"WebRTC chưa khởi tạo được.";
        return nil;
    }

    RTCConfiguration *configuration = [RTCConfiguration new];
    configuration.sdpSemantics = RTCSdpSemanticsUnifiedPlan;
    configuration.iceTransportPolicy = RTCIceTransportPolicyAll;
    configuration.continualGatheringPolicy = RTCContinualGatheringPolicyGatherOnce;
    RTCMediaConstraints *constraints = [[RTCMediaConstraints alloc] initWithMandatoryConstraints:nil optionalConstraints:nil];
    H2WebRTCPeer *peer = [H2WebRTCPeer new];
    peer.iceComplete = dispatch_semaphore_create(0);
    __weak typeof(self) weakSelf = self;
    peer.stateHandler = ^(H2WebRTCPeer *changedPeer, RTCPeerConnectionState state) {
        if (state == RTCPeerConnectionStateFailed || state == RTCPeerConnectionStateClosed) {
            [weakSelf removePeer:changedPeer];
        }
    };
    peer.connection = [_factory peerConnectionWithConfiguration:configuration constraints:constraints delegate:peer];
    if (!peer.connection || ![peer.connection addTrack:_track streamIds:@[@"h2-stream"]]) {
        if (error) *error = @"Không tạo được WebRTC peer hoặc video sender.";
        return nil;
    }

    dispatch_semaphore_t remoteReady = dispatch_semaphore_create(0);
    dispatch_semaphore_t answerReady = dispatch_semaphore_create(0);
    dispatch_semaphore_t localReady = dispatch_semaphore_create(0);
    __block NSError *failure = nil;
    __block RTCSessionDescription *answer = nil;
    RTCSessionDescription *remoteDescription = [[RTCSessionDescription alloc] initWithType:RTCSdpTypeOffer sdp:offer];
    [peer.connection setRemoteDescription:remoteDescription completionHandler:^(NSError *remoteError) {
        failure = remoteError;
        dispatch_semaphore_signal(remoteReady);
    }];
    if (dispatch_semaphore_wait(remoteReady, dispatch_time(DISPATCH_TIME_NOW, 5 * NSEC_PER_SEC)) != 0 || failure) {
        [peer.connection close];
        if (error) *error = failure.localizedDescription ?: @"WebRTC hết thời gian đặt SDP offer.";
        return nil;
    }

    [peer.connection answerForConstraints:constraints completionHandler:^(RTCSessionDescription *description, NSError *answerError) {
        answer = description;
        failure = answerError;
        dispatch_semaphore_signal(answerReady);
    }];
    if (dispatch_semaphore_wait(answerReady, dispatch_time(DISPATCH_TIME_NOW, 5 * NSEC_PER_SEC)) != 0 || !answer || failure) {
        [peer.connection close];
        if (error) *error = failure.localizedDescription ?: @"WebRTC hết thời gian tạo SDP answer.";
        return nil;
    }

    [peer.connection setLocalDescription:answer completionHandler:^(NSError *localError) {
        failure = localError;
        dispatch_semaphore_signal(localReady);
    }];
    if (dispatch_semaphore_wait(localReady, dispatch_time(DISPATCH_TIME_NOW, 5 * NSEC_PER_SEC)) != 0 || failure) {
        [peer.connection close];
        if (error) *error = failure.localizedDescription ?: @"WebRTC hết thời gian đặt SDP answer.";
        return nil;
    }

    if (peer.connection.iceGatheringState != RTCIceGatheringStateComplete) {
        dispatch_semaphore_wait(peer.iceComplete, dispatch_time(DISPATCH_TIME_NOW, 3 * NSEC_PER_SEC));
    }
    NSString *localSDP = peer.connection.localDescription.sdp ?: answer.sdp;
    @synchronized (_peers) { [_peers addObject:peer]; }
    [self startCaptureIfNeeded];
    return localSDP;
}

- (void)dealloc {
    atomic_store(&_capturing, NO);
    if (_pixelBufferPool) CVPixelBufferPoolRelease(_pixelBufferPool);
}

@end
