#import <NetworkExtension/NetworkExtension.h>
#import "tun2proxy.h"

static const NSUInteger H2TunnelMTU = 1500;
static NSString * const H2TunnelLogPath = @"/var/mobile/Library/Preferences/com.h2phone.tunnel.log";

static void H2TunnelLog(NSString *message) {
    NSString *line = [NSString stringWithFormat:@"%@ %@\n", NSDate.date, message];
    NSData *data = [line dataUsingEncoding:NSUTF8StringEncoding];
    if (![[NSFileManager defaultManager] fileExistsAtPath:H2TunnelLogPath]) [data writeToFile:H2TunnelLogPath atomically:YES];
    else {
        NSFileHandle *handle = [NSFileHandle fileHandleForWritingAtPath:H2TunnelLogPath];
        [handle seekToEndOfFile]; [handle writeData:data]; [handle closeFile];
    }
}

@interface H2PacketTunnelProvider : NEPacketTunnelProvider
@property (atomic, assign) BOOL engineRunning;
@end

@implementation H2PacketTunnelProvider

- (int)tunnelFileDescriptor {
    @try {
        id socket = [self.packetFlow valueForKey:@"socket"];
        id descriptor = [socket valueForKey:@"fileDescriptor"];
        if ([descriptor respondsToSelector:@selector(intValue)]) return [descriptor intValue];
    } @catch (__unused NSException *exception) {}
    @try {
        id descriptor = [self.packetFlow valueForKeyPath:@"socket.fileDescriptor"];
        if ([descriptor respondsToSelector:@selector(intValue)]) return [descriptor intValue];
    } @catch (__unused NSException *exception) {}
    return -1;
}

- (void)startTunnelWithOptions:(NSDictionary<NSString *, NSObject *> *)options completionHandler:(void (^)(NSError * _Nullable))completionHandler {
    (void)options;
    H2TunnelLog(@"provider start");
    NETunnelProviderProtocol *protocol = (NETunnelProviderProtocol *)self.protocolConfiguration;
    NSString *proxyURL = protocol.providerConfiguration[@"proxyURL"];
    if (![proxyURL isKindOfClass:NSString.class] || proxyURL.length == 0) {
        H2TunnelLog(@"missing proxy configuration");
        completionHandler([NSError errorWithDomain:@"com.h2phone.tunnel" code:1 userInfo:@{NSLocalizedDescriptionKey: @"Thiếu cấu hình proxy."}]);
        return;
    }

    NEPacketTunnelNetworkSettings *settings = [[NEPacketTunnelNetworkSettings alloc] initWithTunnelRemoteAddress:protocol.serverAddress ?: @"proxy"];
    NEIPv4Settings *ipv4 = [[NEIPv4Settings alloc] initWithAddresses:@[@"10.8.0.2"] subnetMasks:@[@"255.255.255.0"]];
    ipv4.includedRoutes = @[[NEIPv4Route defaultRoute]];
    settings.IPv4Settings = ipv4;
    NEDNSSettings *dns = [[NEDNSSettings alloc] initWithServers:@[@"198.18.0.1"]];
    dns.matchDomains = @[@""];
    settings.DNSSettings = dns;
    settings.MTU = @(H2TunnelMTU);

    __weak typeof(self) weakSelf = self;
    [self setTunnelNetworkSettings:settings completionHandler:^(NSError *error) {
        if (error) { H2TunnelLog([NSString stringWithFormat:@"network settings failed: %@/%ld", error.domain, (long)error.code]); completionHandler(error); return; }
        int tunFD = [weakSelf tunnelFileDescriptor];
        if (tunFD < 0) {
            H2TunnelLog(@"utun file descriptor unavailable");
            completionHandler([NSError errorWithDomain:@"com.h2phone.tunnel" code:2 userInfo:@{NSLocalizedDescriptionKey: @"Không lấy được file descriptor của utun."}]);
            return;
        }
        NSString *safeProxyURL = [[proxyURL stringByReplacingOccurrencesOfString:@"\\" withString:@"%5C"] stringByReplacingOccurrencesOfString:@"\"" withString:@"%22"];
        NSString *arguments = [NSString stringWithFormat:@"tun2proxy --tun-fd %d --close-fd-on-drop false --proxy \"%@\" --dns virtual --dns-addr 198.18.0.1 --tcp-mss 1360 --verbosity info", tunFD, safeProxyURL];
        weakSelf.engineRunning = YES;
        H2TunnelLog([NSString stringWithFormat:@"engine start fd=%d", tunFD]);
        dispatch_async(dispatch_get_global_queue(QOS_CLASS_USER_INITIATED, 0), ^{
            int result = tun2proxy_run_with_cli_args(arguments.UTF8String, (uint16_t)H2TunnelMTU, true);
            weakSelf.engineRunning = NO;
            H2TunnelLog([NSString stringWithFormat:@"engine stopped code=%d", result]);
            if (result != 0) [weakSelf cancelTunnelWithError:[NSError errorWithDomain:@"com.h2phone.tunnel" code:result userInfo:@{NSLocalizedDescriptionKey: [NSString stringWithFormat:@"tun2proxy đã dừng (mã %d).", result]}]];
        });
        completionHandler(nil);
    }];
}

- (void)stopTunnelWithReason:(NEProviderStopReason)reason completionHandler:(void (^)(void))completionHandler {
    (void)reason;
    H2TunnelLog([NSString stringWithFormat:@"provider stop reason=%ld", (long)reason]);
    if (self.engineRunning) tun2proxy_stop();
    self.engineRunning = NO;
    completionHandler();
}

@end
