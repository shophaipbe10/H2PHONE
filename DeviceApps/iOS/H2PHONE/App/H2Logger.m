#import "H2Logger.h"
#import "H2ConfigManager.h"

static NSString *LogTypeName(LogType type) {
    switch (type) {
        case LogTypeProfile: return @"PROFILE";
        case LogTypeBackup: return @"BACKUP";
        case LogTypeProxy: return @"PROXY";
        case LogTypeSystem: return @"SYSTEM";
    }
}

static NSString *LogLevelName(LogLevel level) {
    switch (level) {
        case LogLevelWarning: return @"WARNING";
        case LogLevelError: return @"ERROR";
        case LogLevelInfo: return @"INFO";
    }
}

@implementation H2Logger

+ (void)log:(NSString *)message type:(LogType)type level:(LogLevel)level {
    if (!message.length) return;
    NSString *entry = [NSString stringWithFormat:@"[%@][%@] %@", LogLevelName(level), LogTypeName(type), message];
    [[H2ConfigManager sharedManager] appendLog:entry];
}

@end
