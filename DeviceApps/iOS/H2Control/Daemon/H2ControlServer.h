#import <Foundation/Foundation.h>

NS_ASSUME_NONNULL_BEGIN
@interface H2ControlServer : NSObject
- (instancetype)initWithPort:(uint16_t)port;
- (BOOL)run;
@end
NS_ASSUME_NONNULL_END
