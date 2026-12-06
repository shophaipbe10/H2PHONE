#import <Foundation/Foundation.h>

NS_ASSUME_NONNULL_BEGIN
@interface H2VideoEncoder : NSObject
- (instancetype)initWithOutputPath:(NSString *)path framesPerSecond:(NSInteger)fps bitrate:(NSInteger)bitrate;
- (BOOL)runWithError:(NSString * _Nullable * _Nullable)error;
@end
NS_ASSUME_NONNULL_END
