#import <Foundation/Foundation.h>

NS_ASSUME_NONNULL_BEGIN
@protocol H2TunnelDaemonProtocol
- (void)diagnoseUTUNWithReply:(void (^)(BOOL success, NSString *message))reply;
- (void)stopTunnelWithReply:(void (^)(BOOL success, NSString *message))reply;
- (void)tunnelStatusWithReply:(void (^)(BOOL connected, NSString *message))reply;
@end
NS_ASSUME_NONNULL_END
