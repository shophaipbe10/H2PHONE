#import <Foundation/Foundation.h>

typedef NS_ENUM(NSInteger, LogType) {
    LogTypeSystem,
    LogTypeProfile,
    LogTypeBackup,
    LogTypeProxy,
};

typedef NS_ENUM(NSInteger, LogLevel) {
    LogLevelInfo,
    LogLevelWarning,
    LogLevelError,
};

NS_ASSUME_NONNULL_BEGIN

@interface H2Logger : NSObject
+ (void)log:(NSString *)message type:(LogType)type level:(LogLevel)level;
@end

NS_ASSUME_NONNULL_END
