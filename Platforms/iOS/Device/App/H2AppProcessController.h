#import <Foundation/Foundation.h>

NS_ASSUME_NONNULL_BEGIN

@interface H2AppProcessController : NSObject
/// Call on a background queue. YES records repeated empty samples of the main app and bundled executables,
/// matching main-container metadata and an empty vnode event queue at the final observation.
/// System-managed transfers can remain queued outside this container and relaunch the app or its extensions.
/// A live backup or cleanup requires independent writer exclusion through the entire operation.
- (BOOL)terminateAndWaitForBundleID:(NSString *)bundleID timeout:(NSTimeInterval)timeout error:(NSError **)error;
@end

NS_ASSUME_NONNULL_END
