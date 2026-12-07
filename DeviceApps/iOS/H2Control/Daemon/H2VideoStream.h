#import <Foundation/Foundation.h>

NS_ASSUME_NONNULL_BEGIN
@interface H2VideoStream : NSObject
+ (instancetype)shared;
- (BOOL)serveWebSocket:(int)client requestHeaders:(NSString *)headers error:(NSString * _Nullable * _Nullable)error;
@end
NS_ASSUME_NONNULL_END
