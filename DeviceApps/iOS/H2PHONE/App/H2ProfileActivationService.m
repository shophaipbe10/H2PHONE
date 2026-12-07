#import "H2ProfileActivationService.h"
#import "H2ConfigManager.h"
#import "H2Logger.h"

static NSString *ActivationFailureMessage(id value, NSString *fallback) {
    if ([value isKindOfClass:NSError.class]) {
        NSError *error = value;
        id description = error.userInfo[NSLocalizedDescriptionKey];
        if ([description isKindOfClass:NSString.class] && [description length] > 0) {
            return description;
        }
        return [NSString stringWithFormat:@"%@ (%ld)", error.domain ?: @"ProfileActivation", (long)error.code];
    }
    if ([value isKindOfClass:NSString.class] && [value length] > 0) {
        return value;
    }
    return fallback;
}

@implementation H2ProfileActivationService

+ (void)logDiagnostic:(NSString *)message {
    [H2Logger log:message type:LogTypeProfile level:LogLevelInfo];
}

+ (BOOL)activateProfile:(NSDictionary<NSString *, id> *)profile
            enabledApps:(NSArray<NSString *> *)enabledApps
                  error:(NSError **)error {
    return [[H2ConfigManager sharedManager] activateGeneratedProfile:profile enabledApps:enabledApps error:error];
}

+ (BOOL)restoreOriginal:(NSError **)error {
    return [[H2ConfigManager sharedManager] restoreOriginal:error];
}

+ (BOOL)setAppEnabled:(BOOL)enabled
              bundleID:(NSString *)bundleID
        failureMessage:(NSString **)failureMessage {
    @try {
        NSError *nativeError = nil;
        BOOL success = [[H2ConfigManager sharedManager] setAppEnabled:enabled bundleID:bundleID error:&nativeError];
        if (!success && failureMessage) {
            *failureMessage = ActivationFailureMessage((id)nativeError, @"Không thể cập nhật Fake Info cho ứng dụng.");
        }
        return success;
    } @catch (NSException *exception) {
        NSString *message = exception.reason.length ? exception.reason : exception.name;
        [H2Logger log:[@"Fake Info exception: " stringByAppendingString:message ?: @"Unknown"] type:LogTypeProfile level:LogLevelError];
        if (failureMessage) *failureMessage = message.length ? message : @"Không thể cập nhật Fake Info cho ứng dụng.";
        return NO;
    }
}

+ (BOOL)activateProfile:(NSDictionary<NSString *, id> *)profile
            enabledApps:(NSArray<NSString *> *)enabledApps
         failureMessage:(NSString **)failureMessage {
    NSError *nativeError = nil;
    BOOL success = [self activateProfile:profile enabledApps:enabledApps error:&nativeError];
    if (!success && failureMessage) {
        *failureMessage = ActivationFailureMessage((id)nativeError, @"Không thể áp dụng Device Profile.");
    }
    return success;
}

+ (BOOL)restoreOriginalWithFailureMessage:(NSString **)failureMessage {
    NSError *nativeError = nil;
    BOOL success = [self restoreOriginal:&nativeError];
    if (!success && failureMessage) {
        *failureMessage = ActivationFailureMessage((id)nativeError, @"Không thể khôi phục Device Profile gốc.");
    }
    return success;
}

@end
