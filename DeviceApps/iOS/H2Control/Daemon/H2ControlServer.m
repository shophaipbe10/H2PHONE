#import "H2ControlServer.h"
#import "H2ScreenBackend.h"
#import "H2VideoStream.h"
#import "H2WebRTCService.h"
#import <arpa/inet.h>
#import <netinet/in.h>
#import <signal.h>
#import <sys/socket.h>
#import <sys/utsname.h>
#import <unistd.h>

static const NSUInteger MaximumRequestBytes = 128 * 1024;

static BOOL SendAll(int fd, const void *bytes, size_t length) {
    const uint8_t *cursor = bytes;
    while (length) { ssize_t sent = send(fd, cursor, length, 0); if (sent <= 0) return NO; cursor += sent; length -= (size_t)sent; }
    return YES;
}

static void SendResponse(int fd, NSInteger status, NSString *type, NSData *body) {
    NSString *reason = status == 200 ? @"OK" : status == 204 ? @"No Content" : status == 404 ? @"Not Found" : @"Bad Request";
    NSString *header = [NSString stringWithFormat:@"HTTP/1.1 %ld %@\r\nContent-Type: %@\r\nContent-Length: %lu\r\nAccess-Control-Allow-Origin: *\r\nAccess-Control-Allow-Methods: GET, POST, OPTIONS\r\nAccess-Control-Allow-Headers: Content-Type\r\nCache-Control: no-store\r\nConnection: close\r\n\r\n", (long)status, reason, type, (unsigned long)body.length];
    NSData *headerData = [header dataUsingEncoding:NSUTF8StringEncoding];
    SendAll(fd, headerData.bytes, headerData.length);
    if (body.length) SendAll(fd, body.bytes, body.length);
}

static NSData *JSONData(id object) { return [NSJSONSerialization dataWithJSONObject:object options:0 error:nil] ?: [NSData data]; }

static void SendJSON(int fd, NSInteger status, id object) { SendResponse(fd, status, @"application/json; charset=utf-8", JSONData(object)); }

static NSDictionary *JSONBody(NSData *request, NSRange headerEnd) {
    if (headerEnd.location == NSNotFound) return @{};
    NSUInteger offset = NSMaxRange(headerEnd);
    if (offset >= request.length) return @{};
    NSData *body = [request subdataWithRange:NSMakeRange(offset, request.length - offset)];
    id value = [NSJSONSerialization JSONObjectWithData:body options:0 error:nil];
    return [value isKindOfClass:NSDictionary.class] ? value : @{};
}

@interface H2ControlServer () { uint16_t _port; int _socket; }
@end

@implementation H2ControlServer

- (instancetype)initWithPort:(uint16_t)port { if ((self = [super init])) { _port = port; _socket = -1; signal(SIGPIPE, SIG_IGN); } return self; }

- (void)serveClient:(int)client {
    @autoreleasepool {
        NSMutableData *request = [NSMutableData data];
        uint8_t buffer[8192]; NSRange headerEnd = NSMakeRange(NSNotFound, 0); NSUInteger expected = 0;
        while (request.length < MaximumRequestBytes) {
            ssize_t count = recv(client, buffer, sizeof(buffer), 0); if (count <= 0) break;
            [request appendBytes:buffer length:(NSUInteger)count];
            if (headerEnd.location == NSNotFound) {
                NSData *delimiter = [@"\r\n\r\n" dataUsingEncoding:NSUTF8StringEncoding];
                headerEnd = [request rangeOfData:delimiter options:0 range:NSMakeRange(0, request.length)];
                if (headerEnd.location != NSNotFound) {
                    NSString *headers = [[NSString alloc] initWithData:[request subdataWithRange:NSMakeRange(0, headerEnd.location)] encoding:NSUTF8StringEncoding];
                    NSRegularExpression *regex = [NSRegularExpression regularExpressionWithPattern:@"(?i)Content-Length:\\s*(\\d+)" options:0 error:nil];
                    NSTextCheckingResult *match = [regex firstMatchInString:headers options:0 range:NSMakeRange(0, headers.length)];
                    if (match.numberOfRanges > 1) expected = (NSUInteger)[[headers substringWithRange:[match rangeAtIndex:1]] integerValue];
                }
            }
            if (headerEnd.location != NSNotFound && request.length >= NSMaxRange(headerEnd) + expected) break;
        }
        NSString *head = headerEnd.location != NSNotFound ? [[NSString alloc] initWithData:[request subdataWithRange:NSMakeRange(0, headerEnd.location)] encoding:NSUTF8StringEncoding] : @"";
        NSString *line = [head componentsSeparatedByString:@"\r\n"].firstObject ?: @"";
        NSArray *parts = [line componentsSeparatedByString:@" "];
        NSString *method = parts.count > 0 ? parts[0] : @"";
        NSString *path = parts.count > 1 ? [parts[1] componentsSeparatedByString:@"?"].firstObject : @"";
        H2ScreenBackend *backend = H2ScreenBackend.shared;
        if ([method isEqualToString:@"OPTIONS"]) SendResponse(client, 204, @"text/plain", [NSData data]);
        else if ([method isEqualToString:@"GET"] && [path isEqualToString:@"/health"]) {
            struct utsname info = {0}; uname(&info);
            SendJSON(client, 200, @{ @"ok": @YES, @"service": @"H2Control", @"version": @"0.4.0",
                @"device": NSProcessInfo.processInfo.hostName ?: @"iPhone",
                @"machine": [NSString stringWithUTF8String:info.machine] ?: @"", @"capabilities": backend.capabilities });
        } else if ([method isEqualToString:@"GET"] && [path isEqualToString:@"/video"]) {
            NSString *error = nil;
            if (![H2VideoStream.shared serveWebSocket:client requestHeaders:head error:&error] && error) NSLog(@"H2Control video: %@", error);
            close(client);
            return;
        } else if ([method isEqualToString:@"GET"] && [path isEqualToString:@"/screen.jpg"]) {
            NSString *error = nil; NSData *jpeg = [backend captureJPEGWithQuality:0.58 error:&error];
            if (jpeg) SendResponse(client, 200, @"image/jpeg", jpeg); else SendJSON(client, 400, @{ @"ok": @NO, @"error": error ?: @"Capture failed" });
        } else if ([method isEqualToString:@"POST"] && [path isEqualToString:@"/webrtc/offer"]) {
            NSDictionary *body = JSONBody(request, headerEnd); NSString *offer = body[@"sdp"]; NSString *error = nil;
            NSString *answer = [offer isKindOfClass:NSString.class] ? [H2WebRTCService.shared answerForOffer:offer error:&error] : nil;
            SendJSON(client, answer ? 200 : 400, answer ? @{ @"type": @"answer", @"sdp": answer } : @{ @"ok": @NO, @"error": error ?: @"SDP offer không hợp lệ." });
        } else if ([method isEqualToString:@"POST"] && [path isEqualToString:@"/tap"]) {
            NSDictionary *body = JSONBody(request, headerEnd); BOOL ok = [backend tapAtX:[body[@"x"] doubleValue] y:[body[@"y"] doubleValue]];
            SendJSON(client, ok ? 200 : 400, @{ @"ok": @(ok) });
        } else if ([method isEqualToString:@"POST"] && [path isEqualToString:@"/swipe"]) {
            NSDictionary *body = JSONBody(request, headerEnd); double duration = body[@"duration"] ? [body[@"duration"] doubleValue] : 0.3;
            BOOL ok = [backend swipeFromX:[body[@"startX"] doubleValue] y:[body[@"startY"] doubleValue] toX:[body[@"endX"] doubleValue] y:[body[@"endY"] doubleValue] duration:duration];
            SendJSON(client, ok ? 200 : 400, @{ @"ok": @(ok) });
        } else if ([method isEqualToString:@"POST"] && [path isEqualToString:@"/touch/begin"]) {
            NSDictionary *body = JSONBody(request, headerEnd);
            BOOL ok = [backend touchBeginAtX:[body[@"x"] doubleValue] y:[body[@"y"] doubleValue] touchID:[body[@"id"] unsignedIntegerValue] ?: 0];
            SendJSON(client, ok ? 200 : 400, @{ @"ok": @(ok) });
        } else if ([method isEqualToString:@"POST"] && [path isEqualToString:@"/touch/move"]) {
            NSDictionary *body = JSONBody(request, headerEnd);
            BOOL ok = [backend touchMoveToX:[body[@"x"] doubleValue] y:[body[@"y"] doubleValue] touchID:[body[@"id"] unsignedIntegerValue] ?: 0];
            SendJSON(client, ok ? 200 : 400, @{ @"ok": @(ok) });
        } else if ([method isEqualToString:@"POST"] && [path isEqualToString:@"/touch/end"]) {
            NSDictionary *body = JSONBody(request, headerEnd);
            BOOL ok = [backend touchEndAtX:[body[@"x"] doubleValue] y:[body[@"y"] doubleValue] touchID:[body[@"id"] unsignedIntegerValue] ?: 0];
            SendJSON(client, ok ? 200 : 400, @{ @"ok": @(ok) });
        } else if ([method isEqualToString:@"POST"] && [path isEqualToString:@"/multitouch"]) {
            NSDictionary *body = JSONBody(request, headerEnd);
            NSArray *points = body[@"points"]; NSUInteger phase = [body[@"phase"] unsignedIntegerValue];
            BOOL ok = [points isKindOfClass:NSArray.class] && [backend multiTouchWithPoints:points phase:phase];
            SendJSON(client, ok ? 200 : 400, @{ @"ok": @(ok) });
        } else SendJSON(client, 404, @{ @"ok": @NO, @"error": @"Endpoint not found" });
        close(client);
    }
}

- (BOOL)run {
    _socket = socket(AF_INET6, SOCK_STREAM, 0); if (_socket < 0) return NO;
    int yes = 1, no = 0; setsockopt(_socket, SOL_SOCKET, SO_REUSEADDR, &yes, sizeof(yes)); setsockopt(_socket, IPPROTO_IPV6, IPV6_V6ONLY, &no, sizeof(no));
    struct sockaddr_in6 address = {0}; address.sin6_len = sizeof(address); address.sin6_family = AF_INET6; address.sin6_port = htons(_port); address.sin6_addr = in6addr_any;
    if (bind(_socket, (struct sockaddr *)&address, sizeof(address)) || listen(_socket, 16)) return NO;
    NSLog(@"H2Control listening on %u", _port);
    while (YES) { int client = accept(_socket, NULL, NULL); if (client < 0) continue; dispatch_async(dispatch_get_global_queue(QOS_CLASS_USER_INITIATED, 0), ^{ [self serveClient:client]; }); }
    return YES;
}
@end
