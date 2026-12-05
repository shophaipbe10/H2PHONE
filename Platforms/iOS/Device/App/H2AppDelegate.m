#import "H2AppDelegate.h"
#import "H2ConfigManager.h"
#import "H2AppDataBackupService.h"
#import <H2PHONE-Swift.h>

static NSString *LastCrashPath(void) {
    return [NSHomeDirectory() stringByAppendingPathComponent:@"Documents/last-objective-c-exception.txt"];
}

static void UncaughtExceptionHandler(NSException *exception) {
    NSArray<NSString *> *recentLogs = [[H2ConfigManager sharedManager] recentLogs];
    NSUInteger start = recentLogs.count > 12 ? recentLogs.count - 12 : 0;
    NSString *diagnostic = [NSString stringWithFormat:
        @"Exception: %@\nReason: %@\n\nLast operations:\n%@\n\nCall stack:\n%@",
        exception.name ?: @"Unknown",
        exception.reason ?: @"Unknown",
        [[recentLogs subarrayWithRange:NSMakeRange(start, recentLogs.count - start)] componentsJoinedByString:@"\n"],
        [exception.callStackSymbols componentsJoinedByString:@"\n"]];
    [diagnostic writeToFile:LastCrashPath() atomically:YES encoding:NSUTF8StringEncoding error:nil];
}

static NSString *ConsumeLastCrashDiagnostic(void) {
    NSString *diagnostic = [NSString stringWithContentsOfFile:LastCrashPath() encoding:NSUTF8StringEncoding error:nil];
    if (diagnostic.length) [NSFileManager.defaultManager removeItemAtPath:LastCrashPath() error:nil];
    return diagnostic;
}

@implementation H2AppDelegate
- (BOOL)application:(UIApplication *)application didFinishLaunchingWithOptions:(NSDictionary *)launchOptions {
    NSString *lastCrashDiagnostic = ConsumeLastCrashDiagnostic();
    NSSetUncaughtExceptionHandler(&UncaughtExceptionHandler);
    [H2AppDataBackupService recoverIfNeeded:nil];
    self.window = [[UIWindow alloc] initWithFrame:UIScreen.mainScreen.bounds];
    self.window.rootViewController = [H2RootViewControllerFactory makeRootViewController];
    [self.window makeKeyAndVisible];
    [[H2ConfigManager sharedManager] publishRuntimeState];
    if (lastCrashDiagnostic.length) {
        dispatch_async(dispatch_get_main_queue(), ^{
            UIAlertController *alert = [UIAlertController alertControllerWithTitle:@"Lỗi lần chạy trước"
                message:lastCrashDiagnostic preferredStyle:UIAlertControllerStyleAlert];
            [alert addAction:[UIAlertAction actionWithTitle:@"Đóng" style:UIAlertActionStyleCancel handler:nil]];
            [self.window.rootViewController presentViewController:alert animated:YES completion:nil];
        });
    }
    return YES;
}

- (void)applicationDidBecomeActive:(UIApplication *)application {
    [[H2ConfigManager sharedManager] publishRuntimeState];
}
@end
