#import "H2VideoStream.h"
#import "../VideoWorker/H2VideoProtocol.h"
#import <CommonCrypto/CommonDigest.h>
#import <mach-o/dyld.h>
#import <signal.h>
#import <spawn.h>
#import <sys/socket.h>
#import <sys/wait.h>
#import <unistd.h>

extern char **environ;

static BOOL H2SendAll(int fd, const void *bytes, size_t length) {
    const uint8_t *cursor = bytes;
    while (length) { ssize_t sent = send(fd, cursor, length, 0); if (sent <= 0) return NO; cursor += sent; length -= (size_t)sent; }
    return YES;
}

static BOOL H2SendBinary(int fd, NSData *payload) {
    uint8_t header[10] = { 0x82 }; NSUInteger count = payload.length, headerLength;
    if (count < 126) { header[1] = (uint8_t)count; headerLength = 2; }
    else if (count <= UINT16_MAX) { header[1] = 126; header[2] = count >> 8; header[3] = count; headerLength = 4; }
    else { header[1] = 127; uint64_t value = CFSwapInt64HostToBig((uint64_t)count); memcpy(header + 2, &value, 8); headerLength = 10; }
    return H2SendAll(fd, header, headerLength) && H2SendAll(fd, payload.bytes, payload.length);
}

static NSString *H2Sibling(NSString *name) {
    uint32_t size = 0; _NSGetExecutablePath(NULL, &size); NSMutableData *buffer = [NSMutableData dataWithLength:size + 1];
    if (_NSGetExecutablePath(buffer.mutableBytes, &size) == 0) {
        NSString *path = [[[NSString stringWithUTF8String:buffer.bytes] stringByDeletingLastPathComponent] stringByAppendingPathComponent:name];
        if ([NSFileManager.defaultManager isExecutableFileAtPath:path]) return path;
    }
    for (NSString *directory in @[@"/basebin", @"/var/jb/usr/libexec", @"/usr/libexec"]) {
        NSString *path = [directory stringByAppendingPathComponent:name]; if ([NSFileManager.defaultManager isExecutableFileAtPath:path]) return path;
    }
    return nil;
}

@interface H2VideoStream () { NSLock *_lock; pid_t _pid; NSString *_framePath; }
@end

@implementation H2VideoStream
+ (instancetype)shared { static H2VideoStream *value; static dispatch_once_t once; dispatch_once(&once, ^{ value = [self new]; }); return value; }
- (instancetype)init { if ((self = [super init])) { _lock = [NSLock new]; _framePath = [NSTemporaryDirectory() stringByAppendingPathComponent:@"h2control-video.frame"]; } return self; }

- (BOOL)ensureWorker:(NSString **)error {
    [_lock lock]; int status = 0; BOOL running = _pid > 0 && waitpid(_pid, &status, WNOHANG) == 0;
    if (!running) {
        _pid = 0; [NSFileManager.defaultManager removeItemAtPath:_framePath error:nil]; NSString *worker = H2Sibling(@"H2VideoWorker");
        if (!worker) { [_lock unlock]; if (error) *error = @"Không tìm thấy H2VideoWorker."; return NO; }
        const char *argv[] = { worker.fileSystemRepresentation, _framePath.fileSystemRepresentation, "24", "2500000", NULL };
        int result = posix_spawn(&_pid, argv[0], NULL, NULL, (char *const *)argv, environ);
        if (result) { _pid = 0; [_lock unlock]; if (error) *error = [NSString stringWithFormat:@"Không chạy được H2VideoWorker (errno %d).", result]; return NO; }
    }
    [_lock unlock]; return YES;
}

- (BOOL)serveWebSocket:(int)client requestHeaders:(NSString *)headers error:(NSString **)error {
    NSRegularExpression *regex = [NSRegularExpression regularExpressionWithPattern:@"(?im)^Sec-WebSocket-Key:\\s*([^\\r\\n]+)" options:0 error:nil];
    NSTextCheckingResult *match = [regex firstMatchInString:headers options:0 range:NSMakeRange(0, headers.length)];
    if (match.numberOfRanges < 2) { if (error) *error = @"Thiếu Sec-WebSocket-Key."; return NO; }
    NSString *key = [[headers substringWithRange:[match rangeAtIndex:1]] stringByTrimmingCharactersInSet:NSCharacterSet.whitespaceCharacterSet];
    NSData *challenge = [[key stringByAppendingString:@"258EAFA5-E914-47DA-95CA-C5AB0DC85B11"] dataUsingEncoding:NSUTF8StringEncoding];
    uint8_t digest[CC_SHA1_DIGEST_LENGTH]; CC_SHA1(challenge.bytes, (CC_LONG)challenge.length, digest);
    NSString *accept = [[NSData dataWithBytes:digest length:sizeof(digest)] base64EncodedStringWithOptions:0];
    NSString *reply = [NSString stringWithFormat:@"HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: %@\r\n\r\n", accept];
    NSData *replyData = [reply dataUsingEncoding:NSUTF8StringEncoding];
    if (!H2SendAll(client, replyData.bytes, replyData.length) || ![self ensureWorker:error]) return NO;

    uint64_t lastSequence = 0;
    NSUInteger idleFrames = 0;
    useconds_t pollInterval = 5000; // Start with 5ms (200fps capable)

    while (YES) {
        @autoreleasepool {
            NSData *frame = [NSData dataWithContentsOfFile:_framePath options:NSDataReadingMappedIfSafe error:nil];
            if (frame.length >= sizeof(H2VideoFrameHeader)) {
                H2VideoFrameHeader header; [frame getBytes:&header length:sizeof(header)];
                NSUInteger expected = sizeof(header) + header.configurationLength + header.payloadLength;
                if (header.magic == H2VideoFrameMagic && expected == frame.length && header.sequence != lastSequence) {
                    lastSequence = header.sequence;
                    if (!H2SendBinary(client, frame)) break;

                    // Frame sent successfully - speed up polling for next frame
                    idleFrames = 0;
                    pollInterval = 5000; // Reset to 5ms for low latency
                } else {
                    // No new frame - adaptive backoff to reduce CPU usage
                    idleFrames++;
                    if (idleFrames > 3 && pollInterval < 16000) pollInterval = 10000; // After 3 misses, go to ~10ms
                    else if (idleFrames > 10 && pollInterval < 20000) pollInterval = 16000; // After 10 misses, go to ~16ms
                }
            }
        }
        usleep(pollInterval);
    }
    return YES;
}
- (void)dealloc { if (_pid > 0) kill(_pid, SIGTERM); }
@end
