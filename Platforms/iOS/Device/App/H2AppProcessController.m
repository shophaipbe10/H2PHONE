#import "H2AppProcessController.h"
#import "H2AppContainerResolver.h"
#import "H2AppDataBackupTypes.h"
#import <CommonCrypto/CommonDigest.h>
#import <dirent.h>
#import <dlfcn.h>
#import <errno.h>
#import <fcntl.h>
#import <limits.h>
#import <mach/message.h>
#import <math.h>
#import <objc/message.h>
#import <signal.h>
#import <stdint.h>
#import <string.h>
#import <sys/event.h>
#import <sys/stat.h>
#import <unistd.h>

static const NSTimeInterval QuiescenceObservationWindow = 0.3;
static const NSUInteger QuiescenceMinimumSamples = 3;
static const NSTimeInterval TerminationForceDelay = 1.0;

typedef NS_ENUM(NSInteger, AppProcessError) {
    AppProcessInvalidTimeout = 201,
    AppProcessTerminationUnavailable,
    AppProcessObservationUnavailable,
    AppProcessTimedOut,
};

typedef NS_ENUM(NSInteger, AppProcessInventory) {
    AppProcessInventoryUnavailable,
    AppProcessInventoryEmpty,
    AppProcessInventoryActive,
};

@protocol RunningBoardRuntime <NSObject>
@optional
+ (id)identifierWithPid:(pid_t)pid;
+ (id)handleForIdentifier:(id)identifier error:(NSError **)error;
+ (id)predicateMatchingHandle:(id)handle;
+ (id)defaultContextWithExplanation:(NSString *)explanation;
- (id)identity;
- (BOOL)isExtension;
- (id)uuid;
- (id)xpcServiceIdentifier;
- (audit_token_t)auditToken;
- (instancetype)initWithPredicate:(id)predicate context:(id)context;
- (BOOL)execute:(id *)assertion error:(NSError **)error;
@end

static BOOL FailProcessCheck(NSError **error, AppProcessError code, NSString *description) {
    if (error) {
        *error = [NSError errorWithDomain:BackupErrorDomain code:code
                                 userInfo:@{NSLocalizedDescriptionKey: description}];
    }
    return NO;
}

static NSData *ObservedMetadata(const struct stat *attributes) {
    // Reads can update access time. Track fields that describe the object and its changes.
    uint64_t fields[] = {
        attributes->st_dev, attributes->st_ino, attributes->st_mode, attributes->st_nlink,
        attributes->st_uid, attributes->st_gid, attributes->st_size, attributes->st_flags,
        attributes->st_mtimespec.tv_sec, attributes->st_mtimespec.tv_nsec,
        attributes->st_ctimespec.tv_sec, attributes->st_ctimespec.tv_nsec,
        attributes->st_birthtimespec.tv_sec, attributes->st_birthtimespec.tv_nsec,
    };
    return [NSData dataWithBytes:fields length:sizeof(fields)];
}

static BOOL BundleSupportsBackgroundObservation(NSURL *bundleURL, NSString *bundleID) {
    NSURL *infoURL = [bundleURL URLByAppendingPathComponent:@"Info.plist" isDirectory:NO];
    const char *path = infoURL.fileSystemRepresentation;
    if (!path) return NO;
    int descriptor = open(path, O_RDONLY | O_NOFOLLOW_ANY | O_CLOEXEC | O_NONBLOCK);
    if (descriptor < 0) return NO;

    @try {
        const off_t maximumInfoBytes = 4 * 1024 * 1024;
        struct stat before;
        if (fstat(descriptor, &before) != 0 || !S_ISREG(before.st_mode) ||
            before.st_size <= 0 || before.st_size > maximumInfoBytes) return NO;

        NSFileHandle *handle = [[NSFileHandle alloc] initWithFileDescriptor:descriptor closeOnDealloc:NO];
        NSError *readError = nil;
        NSData *data = [handle readDataUpToLength:(NSUInteger)before.st_size + 1 error:&readError];
        struct stat after;
        if (readError || data.length != (NSUInteger)before.st_size || lstat(path, &after) != 0 ||
            ![ObservedMetadata(&before) isEqual:ObservedMetadata(&after)]) return NO;

        NSError *parseError = nil;
        id decoded = [NSPropertyListSerialization propertyListWithData:data options:NSPropertyListImmutable
                                                               format:NULL error:&parseError];
        if (parseError || ![decoded isKindOfClass:NSDictionary.class]) return NO;
        NSDictionary *info = decoded;
        if (![bundleID isEqual:info[@"CFBundleIdentifier"]]) return NO;

        for (NSString *key in @[@"UIBackgroundModes", @"BGTaskSchedulerPermittedIdentifiers", @"WKBackgroundModes"]) {
            id modes = info[key];
            if (modes && ![modes isKindOfClass:NSArray.class]) return NO;
        }
        id backgroundOnly = info[@"LSBackgroundOnly"];
        return !backgroundOnly || [backgroundOnly isKindOfClass:NSNumber.class];
    } @finally {
        close(descriptor);
    }
}

typedef NS_ENUM(NSInteger, ContainerDirectoryScope) {
    ContainerRootDirectory,
    ContainerLibraryDirectory,
    ContainerCachesDirectory,
    ContainerTemporaryDirectory,
    ContainerOtherDirectory,
};

static ContainerDirectoryScope ChildDirectoryScope(ContainerDirectoryScope parent, const char *name) {
    if (parent == ContainerRootDirectory) {
        if (strcmp(name, "Library") == 0) return ContainerLibraryDirectory;
        if (strcmp(name, "tmp") == 0) return ContainerTemporaryDirectory;
    }
    if (parent == ContainerLibraryDirectory && strcmp(name, "Caches") == 0) return ContainerCachesDirectory;
    return ContainerOtherDirectory;
}

typedef NS_ENUM(NSInteger, ContainerWatchState) {
    ContainerWatchUnavailable,
    ContainerWatchUnchanged,
    ContainerWatchChanged,
};

@interface ContainerWatch : NSObject
// Consumes the descriptor, including when registration fails.
- (BOOL)watchDescriptor:(int)descriptor metadata:(NSData *)metadata;
- (ContainerWatchState)pollChanges;
@end

@implementation ContainerWatch {
    int _queue;
    NSMutableData *_descriptors;
}

- (instancetype)init {
    self = [super init];
    if (self) {
        _queue = kqueue();
        if (_queue < 0 || fcntl(_queue, F_SETFD, FD_CLOEXEC) < 0) return nil;
        _descriptors = [NSMutableData data];
    }
    return self;
}

- (BOOL)watchDescriptor:(int)descriptor metadata:(NSData *)metadata {
    if (descriptor < 0) return NO;
    struct kevent change;
    EV_SET(&change, descriptor, EVFILT_VNODE, EV_ADD | EV_CLEAR,
           NOTE_WRITE | NOTE_EXTEND | NOTE_ATTRIB | NOTE_LINK | NOTE_RENAME | NOTE_DELETE | NOTE_REVOKE, 0, NULL);
    struct stat opened;
    if (kevent(_queue, &change, 1, NULL, 0, NULL) != 0 || fstat(descriptor, &opened) != 0 ||
        ![metadata isEqual:ObservedMetadata(&opened)]) {
        close(descriptor);
        return NO;
    }
    [_descriptors appendBytes:&descriptor length:sizeof(descriptor)];
    return YES;
}

- (ContainerWatchState)pollChanges {
    struct timespec immediate = {0, 0};
    struct kevent event;
    int count = kevent(_queue, NULL, 0, &event, 1, &immediate);
    if (count < 0 || (count > 0 && (event.flags & EV_ERROR))) return ContainerWatchUnavailable;
    return count == 0 ? ContainerWatchUnchanged : ContainerWatchChanged;
}

- (void)dealloc {
    if (_queue >= 0) close(_queue);
    const int *descriptors = _descriptors.bytes;
    for (NSUInteger i = 0; i < _descriptors.length / sizeof(int); i++) close(descriptors[i]);
}
@end

// Takes ownership of descriptor. Descendant paths are resolved from open directories.
static NSData *DirectoryFingerprint(int descriptor, dev_t device, NSData *metadata,
                                      ContainerDirectoryScope scope, NSProcessInfo *clock, NSTimeInterval deadline,
                                      ContainerWatch *watch) {
    DIR *directory = fdopendir(descriptor);
    if (!directory) {
        close(descriptor);
        return nil;
    }
    @try {
        struct stat opened;
        if (fstat(descriptor, &opened) != 0 || ![metadata isEqual:ObservedMetadata(&opened)]) return nil;
        if (watch && ![watch watchDescriptor:fcntl(descriptor, F_DUPFD_CLOEXEC, 0) metadata:metadata]) return nil;

        NSMutableArray<NSData *> *children = [NSMutableArray array];
        for (;;) {
            if (clock.systemUptime >= deadline) return nil;
            errno = 0;
            struct dirent *entry = readdir(directory);
            if (!entry) {
                if (errno != 0) return nil;
                break;
            }
            if (strcmp(entry->d_name, ".") == 0 || strcmp(entry->d_name, "..") == 0) continue;
            @autoreleasepool {
                struct stat attributes;
                if (fstatat(descriptor, entry->d_name, &attributes, AT_SYMLINK_NOFOLLOW) != 0 ||
                    attributes.st_dev != device) return nil;

                ContainerDirectoryScope childScope = ChildDirectoryScope(scope, entry->d_name);
                if (childScope == ContainerCachesDirectory || childScope == ContainerTemporaryDirectory) continue;
                if (childScope != ContainerOtherDirectory && !S_ISDIR(attributes.st_mode)) return nil;
                NSData *childMetadata = ObservedMetadata(&attributes);
                if (watch && !S_ISDIR(attributes.st_mode)) {
                    if (!S_ISREG(attributes.st_mode) && !S_ISLNK(attributes.st_mode)) return nil;
                    int leafFD = openat(descriptor, entry->d_name, O_EVTONLY | O_SYMLINK | O_CLOEXEC | O_NONBLOCK);
                    if (![watch watchDescriptor:leafFD metadata:childMetadata]) return nil;
                }
                CC_SHA256_CTX childHash;
                CC_SHA256_Init(&childHash);
                CC_SHA256_Update(&childHash, entry->d_name, (CC_LONG)strlen(entry->d_name) + 1);
                CC_SHA256_Update(&childHash, childMetadata.bytes, (CC_LONG)childMetadata.length);
                if (S_ISDIR(attributes.st_mode)) {
                    int childFD = openat(descriptor, entry->d_name, O_RDONLY | O_DIRECTORY | O_NOFOLLOW | O_CLOEXEC);
                    if (childFD < 0) return nil;
                    NSData *subtree = DirectoryFingerprint(childFD, device, childMetadata, childScope, clock, deadline, watch);
                    if (!subtree) return nil;
                    CC_SHA256_Update(&childHash, subtree.bytes, CC_SHA256_DIGEST_LENGTH);
                }
                unsigned char childDigest[CC_SHA256_DIGEST_LENGTH];
                CC_SHA256_Final(childDigest, &childHash);
                [children addObject:[NSData dataWithBytes:childDigest length:sizeof(childDigest)]];
            }
        }

        [children sortUsingComparator:^NSComparisonResult(NSData *left, NSData *right) {
            int order = memcmp(left.bytes, right.bytes, CC_SHA256_DIGEST_LENGTH);
            if (order < 0) return NSOrderedAscending;
            return order == 0 ? NSOrderedSame : NSOrderedDescending;
        }];
        CC_SHA256_CTX directoryHash;
        CC_SHA256_Init(&directoryHash);
        CC_SHA256_Update(&directoryHash, metadata.bytes, (CC_LONG)metadata.length);
        for (NSData *child in children) CC_SHA256_Update(&directoryHash, child.bytes, CC_SHA256_DIGEST_LENGTH);

        if (clock.systemUptime >= deadline || fstat(descriptor, &opened) != 0 ||
            ![metadata isEqual:ObservedMetadata(&opened)]) return nil;
        unsigned char digest[CC_SHA256_DIGEST_LENGTH];
        CC_SHA256_Final(digest, &directoryHash);
        return [NSData dataWithBytes:digest length:sizeof(digest)];
    } @finally {
        closedir(directory);
    }
}

static NSData *ContainerFingerprint(NSURL *containerURL, NSProcessInfo *clock, NSTimeInterval deadline,
                                      struct stat *rootAttributes, ContainerWatch *watch) {
    const char *path = containerURL.fileSystemRepresentation;
    if (!path || clock.systemUptime >= deadline) return nil;
    int descriptor = open(path, O_RDONLY | O_DIRECTORY | O_NOFOLLOW_ANY | O_CLOEXEC);
    if (descriptor < 0) return nil;
    if (fstat(descriptor, rootAttributes) != 0) {
        close(descriptor);
        return nil;
    }
    NSData *metadata = ObservedMetadata(rootAttributes);
    NSData *fingerprint = DirectoryFingerprint(descriptor, rootAttributes->st_dev, metadata,
                                                 ContainerRootDirectory, clock, deadline, watch);
    struct stat current;
    if (!fingerprint || lstat(path, &current) != 0 || ![metadata isEqual:ObservedMetadata(&current)]) return nil;
    return fingerprint;
}

static id FrontBoardService(void) {
    static dispatch_once_t loadFrontBoard;
    dispatch_once(&loadFrontBoard, ^{
        dlopen("/System/Library/PrivateFrameworks/FrontBoardServices.framework/FrontBoardServices", RTLD_LAZY | RTLD_LOCAL);
    });
    Class serviceClass = NSClassFromString(@"FBSSystemService");
    SEL selector = NSSelectorFromString(@"sharedService");
    return [serviceClass respondsToSelector:selector] ? ((id (*)(id, SEL))objc_msgSend)(serviceClass, selector) : nil;
}

static NSString *ProcessPath(const char *path, int length) {
    NSString *processPath = [[NSString alloc] initWithBytes:path length:(NSUInteger)length encoding:NSUTF8StringEncoding];
    if ([processPath hasPrefix:@"/var/"]) return [@"/private" stringByAppendingString:processPath];
    return processPath;
}

static BOOL SignalVerifiedApplication(pid_t pid, NSString *bundlePrefix, int signal) {
    if (pid <= 0) return YES;
    if (bundlePrefix.length == 0) return NO;
    int (*pathForPID)(int, void *, uint32_t) = dlsym(RTLD_DEFAULT, "proc_pidpath");
    if (!pathForPID) return NO;
    char path[4 * PATH_MAX];
    errno = 0;
    int length = pathForPID(pid, path, sizeof(path));
    if (length <= 0) return errno == ESRCH;
    if ((size_t)length >= sizeof(path)) return NO;
    NSString *processPath = ProcessPath(path, length);
    if (![processPath hasPrefix:bundlePrefix]) return NO;
    errno = 0;
    return kill(pid, signal) == 0 || errno == ESRCH;
}

static AppProcessInventory InventoryForBundlePrefix(NSString *bundlePrefix,
                                                       NSDictionary<NSString *, NSString *> *extensionPrefixes,
                                                       NSMutableDictionary<NSNumber *, NSString *> *runningExtensions) {
    int (*listPIDs)(void *, int) = dlsym(RTLD_DEFAULT, "proc_listallpids");
    int (*pathForPID)(int, void *, uint32_t) = dlsym(RTLD_DEFAULT, "proc_pidpath");
    if (!listPIDs || !pathForPID) return AppProcessInventoryUnavailable;

    int estimate = listPIDs(NULL, 0);
    if (estimate <= 0 || estimate >= INT_MAX / (int)sizeof(pid_t) - 32) return AppProcessInventoryUnavailable;

    int capacity = estimate + 32;
    NSMutableData *storage = [NSMutableData dataWithLength:(NSUInteger)capacity * sizeof(pid_t)];
    pid_t *pids = storage.mutableBytes;
    if (!pids) return AppProcessInventoryUnavailable;

    int count = listPIDs(pids, (int)storage.length);
    if (count <= 0 || count >= capacity) return AppProcessInventoryUnavailable;

    BOOL sawSelf = NO;
    BOOL active = NO;
    pid_t ownPID = getpid();
    for (int index = 0; index < count; index++) {
        pid_t pid = pids[index];
        if (pid == 0) continue; // The kernel has no user-space executable.
        if (pid == ownPID) sawSelf = YES;

        char path[4 * PATH_MAX];
        errno = 0;
        int length = pathForPID(pid, path, sizeof(path));
        if (length <= 0) {
            if (errno == ESRCH) continue;
            return AppProcessInventoryUnavailable;
        }
        if ((size_t)length >= sizeof(path)) return AppProcessInventoryUnavailable;

        NSString *processPath = ProcessPath(path, length);
        if (![processPath hasPrefix:@"/"]) return AppProcessInventoryUnavailable;
        if (![processPath hasPrefix:bundlePrefix]) continue;
        active = YES;
        for (NSString *extensionID in extensionPrefixes) {
            if ([processPath hasPrefix:extensionPrefixes[extensionID]]) {
                runningExtensions[@(pid)] = extensionID;
                break;
            }
        }
    }
    if (!sawSelf) return AppProcessInventoryUnavailable;
    return active ? AppProcessInventoryActive : AppProcessInventoryEmpty;
}

static BOOL RequestExtensionTermination(pid_t pid, NSString *extensionID, NSString *extensionPrefix,
                                          NSMutableSet<NSArray *> *requestedExtensionInstances) {
    static dispatch_once_t loadRunningBoard;
    dispatch_once(&loadRunningBoard, ^{
        dlopen("/System/Library/PrivateFrameworks/RunningBoardServices.framework/RunningBoardServices", RTLD_LAZY | RTLD_LOCAL);
    });
    int (*pathForAuditToken)(audit_token_t *, void *, uint32_t) = dlsym(RTLD_DEFAULT, "proc_pidpath_audittoken");
    Class<RunningBoardRuntime> identifierClass = (Class<RunningBoardRuntime>)NSClassFromString(@"RBSProcessIdentifier");
    Class<RunningBoardRuntime> handleClass = (Class<RunningBoardRuntime>)NSClassFromString(@"RBSProcessHandle");
    if (!pathForAuditToken || ![identifierClass respondsToSelector:@selector(identifierWithPid:)] ||
        ![handleClass respondsToSelector:@selector(handleForIdentifier:error:)]) return NO;

    id identifier = [identifierClass identifierWithPid:pid];
    NSError *lookupError = nil;
    id<RunningBoardRuntime> handle = identifier ? [handleClass handleForIdentifier:identifier error:&lookupError] : nil;
    if (lookupError || ![handle respondsToSelector:@selector(identity)] || ![handle respondsToSelector:@selector(auditToken)]) return NO;
    id<RunningBoardRuntime> identity = [handle identity];
    if (![identity respondsToSelector:@selector(isExtension)] || ![identity isExtension] ||
        ![identity respondsToSelector:@selector(uuid)] || ![[identity uuid] isKindOfClass:NSUUID.class] ||
        ![identity respondsToSelector:@selector(xpcServiceIdentifier)] || ![extensionID isEqual:[identity xpcServiceIdentifier]]) return NO;

    // Resolve the executable for the handle's audit token so a reused PID cannot substitute another process.
    audit_token_t token = [handle auditToken];
    char path[4 * PATH_MAX];
    int length = pathForAuditToken(&token, path, sizeof(path));
    if (length <= 0 || (size_t)length >= sizeof(path) || ![ProcessPath(path, length) hasPrefix:extensionPrefix]) return NO;
    NSArray *processInstance = @[@(pid), [NSData dataWithBytes:&token length:sizeof(token)]];
    if ([requestedExtensionInstances containsObject:processInstance]) return YES;

    Class<RunningBoardRuntime> predicateClass = (Class<RunningBoardRuntime>)NSClassFromString(@"RBSProcessPredicate");
    Class<RunningBoardRuntime> contextClass = (Class<RunningBoardRuntime>)NSClassFromString(@"RBSTerminateContext");
    Class requestClass = NSClassFromString(@"RBSTerminateRequest");
    if (![predicateClass respondsToSelector:@selector(predicateMatchingHandle:)] ||
        ![contextClass respondsToSelector:@selector(defaultContextWithExplanation:)] ||
        ![requestClass instancesRespondToSelector:@selector(initWithPredicate:context:)] ||
        ![requestClass instancesRespondToSelector:@selector(execute:error:)]) return NO;

    id predicate = [predicateClass predicateMatchingHandle:handle];
    id context = [contextClass defaultContextWithExplanation:@"Preparing application data backup"];
    if (!predicate || !context) return NO;
    id<RunningBoardRuntime> request = [[requestClass alloc] initWithPredicate:predicate context:context];
    id assertion = nil;
    NSError *terminationError = nil;
    if (![request execute:&assertion error:&terminationError] || terminationError) return NO;
    [requestedExtensionInstances addObject:processInstance];
    return YES;
}

@interface H2AppProcessController ()
- (BOOL)terminateApplicationForBundleID:(NSString *)bundleID timeout:(NSTimeInterval)timeout error:(NSError **)error;
@end

@implementation H2AppProcessController

- (BOOL)terminateAndWaitForBundleID:(NSString *)bundleID timeout:(NSTimeInterval)timeout error:(NSError **)error {
    NSError *failure = nil;
    BOOL success;
    @autoreleasepool {
        NSError *localError = nil;
        success = [self terminateApplicationForBundleID:bundleID timeout:timeout error:&localError];
        failure = localError;
    }
    if (!success && error) *error = failure;
    return success;
}

- (BOOL)terminateApplicationForBundleID:(NSString *)bundleID timeout:(NSTimeInterval)timeout error:(NSError **)error {
    if (!isfinite(timeout) || timeout <= 0) {
        return FailProcessCheck(error, AppProcessInvalidTimeout, @"A positive application termination timeout is required.");
    }
    if (timeout <= QuiescenceObservationWindow) {
        return FailProcessCheck(error, AppProcessTimedOut, @"The timeout is shorter than the required observation window.");
    }
    NSProcessInfo *clock = NSProcessInfo.processInfo;
    NSTimeInterval deadline = clock.systemUptime + timeout;

    H2AppContainerResolver *resolver = [[H2AppContainerResolver alloc] init];
    NSDictionary<NSString *, NSURL *> *extensionURLs = nil;
    NSURL *bundleURL = [resolver bundleURLForBundleID:bundleID extensionBundleURLs:&extensionURLs error:error];
    if (!bundleURL) return NO;
    if (!BundleSupportsBackgroundObservation(bundleURL, bundleID)) {
        return FailProcessCheck(error, AppProcessObservationUnavailable, @"The app's background modes are unsupported or could not be verified.");
    }
    for (NSString *extensionID in extensionURLs) {
        if (!BundleSupportsBackgroundObservation(extensionURLs[extensionID], extensionID)) {
            return FailProcessCheck(error, AppProcessObservationUnavailable, @"An app extension's background modes are unsupported or could not be verified.");
        }
    }
    NSURL *containerURL = [resolver dataContainerURLForBundleID:bundleID error:error];
    if (!containerURL) return NO;
    struct stat originalRoot;
    if (!ContainerFingerprint(containerURL, clock, deadline, &originalRoot, nil)) {
        if (clock.systemUptime >= deadline) {
            return FailProcessCheck(error, AppProcessTimedOut, @"The app data container could not be observed before the timeout.");
        }
        return FailProcessCheck(error, AppProcessObservationUnavailable, @"The persistent app data container could not be observed safely.");
    }
    // Include PlugIns, XPCServices and any other executables in the installed app bundle.
    NSString *bundlePrefix = [bundleURL.path stringByAppendingString:@"/"];
    NSMutableDictionary<NSString *, NSString *> *extensionPrefixes = [NSMutableDictionary dictionary];
    for (NSString *extensionID in extensionURLs) {
        extensionPrefixes[extensionID] = [extensionURLs[extensionID].path stringByAppendingString:@"/"];
    }

    id service = FrontBoardService();
    SEL terminate = NSSelectorFromString(@"terminateApplication:forReason:andReport:withDescription:");
    SEL pidForApplication = NSSelectorFromString(@"pidForApplication:");
    if (![service respondsToSelector:terminate] || ![service respondsToSelector:pidForApplication]) {
        return FailProcessCheck(error, AppProcessTerminationUnavailable, @"Application termination is unavailable on this device.");
    }

    BOOL requestedTermination = NO;
    BOOL forcedTermination = NO;
    NSTimeInterval terminationRequestedAt = 0;
    NSMutableSet<NSArray *> *requestedExtensionInstances = [NSMutableSet set];
    NSData *stableFingerprint = nil;
    NSTimeInterval stableSince = 0;
    NSUInteger stableSamples = 0;
    while (clock.systemUptime < deadline) {
        {
            NSDictionary<NSString *, NSURL *> *currentExtensionURLs = nil;
            NSURL *currentBundleURL = [resolver bundleURLForBundleID:bundleID extensionBundleURLs:&currentExtensionURLs error:error];
            if (!currentBundleURL) return NO;
            NSURL *currentContainerURL = [resolver dataContainerURLForBundleID:bundleID error:error];
            if (!currentContainerURL) return NO;
            if (![currentBundleURL isEqual:bundleURL] || ![currentExtensionURLs isEqualToDictionary:extensionURLs] ||
                ![currentContainerURL isEqual:containerURL]) {
                return FailProcessCheck(error, AppProcessObservationUnavailable, @"The selected application changed while closing.");
            }

            pid_t applicationPID = ((pid_t (*)(id, SEL, id))objc_msgSend)(service, pidForApplication, bundleID);
            NSMutableDictionary<NSNumber *, NSString *> *runningExtensions = [NSMutableDictionary dictionary];
            AppProcessInventory inventory = InventoryForBundlePrefix(bundlePrefix, extensionPrefixes, runningExtensions);
            if (inventory == AppProcessInventoryUnavailable) {
                return FailProcessCheck(error, AppProcessObservationUnavailable, @"The application's background processes could not be verified.");
            }
            if (clock.systemUptime >= deadline) break;

            if (inventory == AppProcessInventoryEmpty && applicationPID <= 0) {
                struct stat currentRoot;
                NSData *fingerprint = ContainerFingerprint(containerURL, clock, deadline, &currentRoot, nil);
                NSTimeInterval observedAt = clock.systemUptime;
                if (observedAt >= deadline) break;
                if (!fingerprint || currentRoot.st_dev != originalRoot.st_dev || currentRoot.st_ino != originalRoot.st_ino) {
                    return FailProcessCheck(error, AppProcessObservationUnavailable, @"The app data container changed during observation or could not be read.");
                }
                if (![fingerprint isEqual:stableFingerprint]) {
                    stableFingerprint = fingerprint;
                    stableSince = observedAt;
                    stableSamples = 1;
                } else {
                    stableSamples++;
                }

                BOOL finalSampleEmpty = NO;
                if (stableSamples >= QuiescenceMinimumSamples && observedAt - stableSince >= QuiescenceObservationWindow) {
                    AppProcessInventory finalInventory = InventoryForBundlePrefix(bundlePrefix, extensionPrefixes, nil);
                    if (finalInventory == AppProcessInventoryUnavailable) {
                        return FailProcessCheck(error, AppProcessObservationUnavailable, @"The application's background processes could not be verified.");
                    }
                    pid_t finalPID = ((pid_t (*)(id, SEL, id))objc_msgSend)(service, pidForApplication, bundleID);
                    finalSampleEmpty = finalInventory == AppProcessInventoryEmpty && finalPID <= 0;
                    if (!finalSampleEmpty) stableFingerprint = nil;
                }
                if (clock.systemUptime >= deadline) break;
                if (finalSampleEmpty) return YES;
            } else {
                stableFingerprint = nil;
                if (deadline - clock.systemUptime <= QuiescenceObservationWindow) break;
                if (!requestedTermination) {
                    const int64_t userRequestedTermination = 1;
                    ((void (*)(id, SEL, id, int64_t, BOOL, id))objc_msgSend)(service, terminate, bundleID,
                        userRequestedTermination, NO, @"Preparing application data backup");
                    if (!SignalVerifiedApplication(applicationPID, bundlePrefix, SIGTERM)) {
                        return FailProcessCheck(error, AppProcessTerminationUnavailable, @"The verified application process could not be terminated.");
                    }
                    requestedTermination = YES;
                    terminationRequestedAt = clock.systemUptime;
                } else if (!forcedTermination && clock.systemUptime - terminationRequestedAt >= TerminationForceDelay) {
                    if (!SignalVerifiedApplication(applicationPID, bundlePrefix, SIGKILL)) {
                        return FailProcessCheck(error, AppProcessTerminationUnavailable, @"The verified application process ignored the termination request.");
                    }
                    forcedTermination = YES;
                }
                for (NSNumber *extensionPID in runningExtensions) {
                    if (clock.systemUptime >= deadline) break;
                    NSString *extensionID = runningExtensions[extensionPID];
                    NSString *extensionPrefix = extensionPrefixes[extensionID];
                    BOOL forceExtension = clock.systemUptime - terminationRequestedAt >= TerminationForceDelay;
                    BOOL requested = RequestExtensionTermination(extensionPID.intValue, extensionID, extensionPrefix, requestedExtensionInstances);
                    // RunningBoard can reject requests on jailbreaks; only signal a revalidated executable.
                    if ((!requested || forceExtension) &&
                        !SignalVerifiedApplication(extensionPID.intValue, extensionPrefix, forceExtension ? SIGKILL : SIGTERM)) {
                        NSMutableDictionary<NSNumber *, NSString *> *remainingExtensions = [NSMutableDictionary dictionary];
                        AppProcessInventory currentInventory = InventoryForBundlePrefix(bundlePrefix, extensionPrefixes, remainingExtensions);
                        if (currentInventory != AppProcessInventoryUnavailable &&
                            ![remainingExtensions[extensionPID] isEqual:extensionID]) continue;
                        return FailProcessCheck(error, AppProcessTerminationUnavailable, @"An application extension could not be closed safely.");
                    }
                }
            }
        }

        NSTimeInterval remaining = deadline - clock.systemUptime;
        if (remaining > 0) [NSThread sleepForTimeInterval:MIN(remaining, 0.1)];
    }
    return FailProcessCheck(error, AppProcessTimedOut, @"The app and its data container could not be observed idle before the timeout.");
}

@end
