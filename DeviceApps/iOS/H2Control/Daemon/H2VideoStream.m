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

static BOOL H2WriteAll(int fd, const void *bytes, size_t length) {
    const uint8_t *cursor = bytes;
    while (length) { ssize_t sent = send(fd, cursor, length, 0); if (sent <= 0) return NO; cursor += sent; length -= (size_t)sent; }
    return YES;
}

static BOOL H2ReadAll(int fd, void *bytes, size_t length) {
    uint8_t *cursor = bytes;
    while (length) { ssize_t count = read(fd, cursor, length); if (count <= 0) return NO; cursor += count; length -= (size_t)count; }
    return YES;
}

static BOOL H2SendBinary(int fd, NSData *payload) {
    uint8_t header[10] = { 0x82 }; NSUInteger count = payload.length, headerLength;
    if (count < 126) { header[1] = (uint8_t)count; headerLength = 2; }
    else if (count <= UINT16_MAX) { header[1] = 126; header[2] = count >> 8; header[3] = count; headerLength = 4; }
    else { header[1] = 127; uint64_t value = CFSwapInt64HostToBig((uint64_t)count); memcpy(header + 2, &value, 8); headerLength = 10; }
    return H2WriteAll(fd, header, headerLength) && H2WriteAll(fd, payload.bytes, payload.length);
}

static NSString *H2WorkerPath(void) {
    uint32_t size = 0; _NSGetExecutablePath(NULL, &size); NSMutableData *buffer = [NSMutableData dataWithLength:size + 1];
    if (_NSGetExecutablePath(buffer.mutableBytes, &size) == 0) {
        NSString *path = [[[NSString stringWithUTF8String:buffer.bytes] stringByDeletingLastPathComponent] stringByAppendingPathComponent:@"H2VideoWorker"];
        if ([NSFileManager.defaultManager isExecutableFileAtPath:path]) return path;
    }
    for (NSString *directory in @[@"/basebin", @"/var/jb/usr/libexec", @"/usr/libexec"]) {
        NSString *path = [directory stringByAppendingPathComponent:@"H2VideoWorker"];
        if ([NSFileManager.defaultManager isExecutableFileAtPath:path]) return path;
    }
    return nil;
}

@implementation H2VideoStream
+ (instancetype)shared { static H2VideoStream *value; static dispatch_once_t once; dispatch_once(&once, ^{ value = [self new]; }); return value; }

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
    if (!H2WriteAll(client, replyData.bytes, replyData.length)) return NO;

    NSString *worker = H2WorkerPath();
    if (!worker) { if (error) *error = @"Không tìm thấy H2VideoWorker."; return NO; }
    int framePipe[2];
    if (pipe(framePipe) != 0) { if (error) *error = @"Không tạo được video pipe."; return NO; }
    posix_spawn_file_actions_t actions; posix_spawn_file_actions_init(&actions);
    posix_spawn_file_actions_adddup2(&actions, framePipe[1], STDOUT_FILENO);
    posix_spawn_file_actions_addclose(&actions, framePipe[0]);
    posix_spawn_file_actions_addclose(&actions, framePipe[1]);
    const char *argv[] = { worker.fileSystemRepresentation, "30", "2200000", NULL };
    pid_t pid = 0; int result = posix_spawn(&pid, argv[0], &actions, NULL, (char *const *)argv, environ);
    posix_spawn_file_actions_destroy(&actions); close(framePipe[1]);
    if (result != 0) { close(framePipe[0]); if (error) *error = [NSString stringWithFormat:@"Không chạy được H2VideoWorker (errno %d).", result]; return NO; }

    while (YES) {
        uint32_t length = 0;
        if (!H2ReadAll(framePipe[0], &length, sizeof(length)) || length < sizeof(H2VideoFrameHeader) || length > 8 * 1024 * 1024) break;
        NSMutableData *frame = [NSMutableData dataWithLength:length];
        if (!H2ReadAll(framePipe[0], frame.mutableBytes, length) || !H2SendBinary(client, frame)) break;
    }
    close(framePipe[0]); kill(pid, SIGTERM); waitpid(pid, NULL, 0);
    return YES;
}
@end
