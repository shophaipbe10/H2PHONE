#import <Foundation/Foundation.h>

NS_ASSUME_NONNULL_BEGIN

@interface H2ProfileActivationService : NSObject
+ (void)logDiagnostic:(NSString *)message NS_SWIFT_NAME(logDiagnostic(_:));
+ (BOOL)activateProfile:(NSDictionary<NSString *, id> *)profile
            enabledApps:(NSArray<NSString *> *)enabledApps
                  error:(NSError **)error;
+ (BOOL)restoreOriginal:(NSError **)error;
+ (BOOL)setAppEnabled:(BOOL)enabled
             bundleID:(NSString *)bundleID
       failureMessage:(NSString * _Nullable * _Nullable)failureMessage;
+ (BOOL)activateProfile:(NSDictionary<NSString *, id> *)profile
            enabledApps:(NSArray<NSString *> *)enabledApps
         failureMessage:(NSString * _Nullable * _Nullable)failureMessage;
+ (BOOL)restoreOriginalWithFailureMessage:(NSString * _Nullable * _Nullable)failureMessage;
@end

NS_ASSUME_NONNULL_END
