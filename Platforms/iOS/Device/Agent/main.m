#import <Foundation/Foundation.h>
#import "H2AgentCredentials.h"
#import "H2AgentRouter.h"
#import <arpa/inet.h>
#import <netinet/in.h>
#import <sys/socket.h>
#import <unistd.h>

static const uint16_t AgentPort = 29482;
static const NSUInteger MaximumRequestBytes = 1024 * 1024;

static void ServeClient(int client) {
    @autoreleasepool {
        NSMutableData *input = [NSMutableData data];
        uint8_t buffer[4096];
        while (input.length <= MaximumRequestBytes) {
            ssize_t count = recv(client, buffer, sizeof(buffer), 0);
            if (count <= 0) break;
            [input appendBytes:buffer length:(NSUInteger)count];
            if (memchr(buffer, '\n', (size_t)count)) break;
        }
        NSRange newline = [input rangeOfData:[NSData dataWithBytes:"\n" length:1] options:0 range:NSMakeRange(0, input.length)];
        if (newline.location != NSNotFound) [input setLength:newline.location];
        NSDictionary *request = input.length <= MaximumRequestBytes
            ? [NSJSONSerialization JSONObjectWithData:input options:0 error:nil]
            : nil;
        NSDictionary *response = [request isKindOfClass:NSDictionary.class]
            ? [H2AgentRouter responseForRequest:request]
            : @{ @"jsonrpc": @"2.0", @"id": NSNull.null, @"error": @{ @"code": @(-32700), @"message": @"JSON không hợp lệ." } };
        NSMutableData *output = [[NSJSONSerialization dataWithJSONObject:response options:0 error:nil] mutableCopy];
        [output appendBytes:"\n" length:1];
        const uint8_t *bytes = output.bytes;
        NSUInteger sent = 0;
        while (sent < output.length) {
            ssize_t count = send(client, bytes + sent, output.length - sent, 0);
            if (count <= 0) break;
            sent += (NSUInteger)count;
        }
        close(client);
    }
}

int main(void) {
    @autoreleasepool {
        [H2AgentCredentials current];
        int server = socket(AF_INET6, SOCK_STREAM, 0);
        if (server < 0) return 1;
        int enabled = 1, disabled = 0;
        setsockopt(server, SOL_SOCKET, SO_REUSEADDR, &enabled, sizeof(enabled));
        setsockopt(server, IPPROTO_IPV6, IPV6_V6ONLY, &disabled, sizeof(disabled));
        struct sockaddr_in6 address = {0};
        address.sin6_len = sizeof(address);
        address.sin6_family = AF_INET6;
        address.sin6_port = htons(AgentPort);
        // USB/usbmux can reach a loopback listener without exposing the API to LAN.
        // Wi-Fi transport must be explicitly enabled only after its TLS/auth boundary is chosen.
        address.sin6_addr = in6addr_loopback;
        if (bind(server, (struct sockaddr *)&address, sizeof(address)) != 0 || listen(server, 16) != 0) return 2;
        NSLog(@"Agent listening on TCP %u", AgentPort);
        while (YES) {
            int client = accept(server, NULL, NULL);
            if (client < 0) continue;
            dispatch_async(dispatch_get_global_queue(QOS_CLASS_UTILITY, 0), ^{ ServeClient(client); });
        }
    }
}
