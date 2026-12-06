#import <Foundation/Foundation.h>

NS_ASSUME_NONNULL_BEGIN

@interface H2TunnelManager : NSObject
+ (void)startType:(NSString *)type
             host:(NSString *)host
             port:(NSString *)port
         username:(NSString *)username
         password:(NSString *)password
       completion:(void (^)(BOOL success, NSString * _Nullable message))completion;
+ (void)stopWithCompletion:(void (^)(BOOL success, NSString * _Nullable message))completion;
+ (void)statusWithCompletion:(void (^)(BOOL connected, BOOL transitioning, NSString * _Nullable message))completion;
+ (NSString *)diagnosticLog;
+ (void)clearDiagnosticLog;
+ (void)appendDiagnosticLog:(NSString *)line;
@end

NS_ASSUME_NONNULL_END
