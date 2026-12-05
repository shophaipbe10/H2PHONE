#import <Foundation/Foundation.h>

NS_ASSUME_NONNULL_BEGIN
@interface H2SystemWiFiProxyClient : NSObject
+ (BOOL)applyType:(NSString *)type host:(NSString *)host port:(NSString *)port username:(NSString *)username password:(NSString *)password errorMessage:(NSString * _Nullable * _Nullable)errorMessage;
+ (void)setPreferXPC:(BOOL)preferXPC;
+ (NSString *)lastLog;
+ (BOOL)restoreWithErrorMessage:(NSString * _Nullable * _Nullable)errorMessage;
@end
NS_ASSUME_NONNULL_END
