#import <Foundation/Foundation.h>

NS_ASSUME_NONNULL_BEGIN
// Helper nối vết chẩn đoán sau dấu này trong message trả về; client tách ra để hiện trong khung log.
static NSString * const HelperLogMarker __attribute__((unused)) = @"\n--LOG--\n";
@protocol H2ProxyHelperProtocol
- (void)applyProxyType:(NSString *)type host:(NSString *)host port:(NSNumber *)port username:(NSString *)username password:(NSString *)password reply:(void (^)(BOOL success, NSString * _Nullable message))reply;
- (void)restoreProxyWithReply:(void (^)(BOOL success, NSString * _Nullable message))reply;
@end
NS_ASSUME_NONNULL_END
