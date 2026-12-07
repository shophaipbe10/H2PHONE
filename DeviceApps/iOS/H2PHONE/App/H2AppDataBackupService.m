#import "H2AppDataBackupService.h"
#import "H2AppContainerResolver.h"
#import "H2AppProcessController.h"
#import "H2AppDataBackupTypes.h"
#import "H2ConfigManager.h"
#import "H2Logger.h"
#import <CommonCrypto/CommonDigest.h>

static NSString *FileDigest(NSURL *url, NSError **error) {
    NSInputStream *stream = [NSInputStream inputStreamWithURL:url];
    [stream open];
    CC_SHA256_CTX context;
    CC_SHA256_Init(&context);
    uint8_t buffer[65536];
    NSInteger count;
    while ((count = [stream read:buffer maxLength:sizeof(buffer)]) > 0) {
        CC_SHA256_Update(&context, buffer, (CC_LONG)count);
    }
    NSError *failure = count < 0 ? stream.streamError : nil;
    [stream close];
    if (count < 0) {
        if (error) *error = failure ?: [NSError errorWithDomain:NSCocoaErrorDomain code:NSFileReadUnknownError userInfo:@{NSURLErrorKey:url}];
        return nil;
    }
    unsigned char digest[CC_SHA256_DIGEST_LENGTH];
    CC_SHA256_Final(digest, &context);
    NSMutableString *hex = [NSMutableString stringWithCapacity:CC_SHA256_DIGEST_LENGTH * 2];
    for (NSUInteger index = 0; index < CC_SHA256_DIGEST_LENGTH; index++) [hex appendFormat:@"%02x", digest[index]];
    return hex;
}

static NSString *Root(void) {
    return [NSHomeDirectory() stringByAppendingPathComponent:@"Documents/AppDataBackups"];
}
static const NSTimeInterval AppQuiescenceTimeout = 30.0;
static void ReportBackupProgress(AppDataProgressBlock progress, NSString *message) {
    [H2Logger log:message type:LogTypeBackup level:LogLevelInfo];
    if (progress) progress(message);
}
static BOOL Fail(NSError **error, NSInteger code, NSString *message) {
    if (error) *error = [NSError errorWithDomain:BackupErrorDomain code:code userInfo:@{NSLocalizedDescriptionKey: message}];
    return NO;
}
static void SetFailureMessage(NSString **output, NSError *error, NSString *fallback) {
    NSString *message = error.localizedDescription.length ? error.localizedDescription : fallback;
    [H2Logger log:message type:LogTypeBackup level:LogLevelError];
    if (output) *output = message;
}
static NSString *RelativeBackupPath(NSURL *url, NSURL *root, NSError **error) {
    // Resolve aliases without following a symbolic-link leaf outside the container.
    NSString *rootPath = root.URLByResolvingSymlinksInPath.path;
    NSString *parentPath = url.URLByDeletingLastPathComponent.URLByResolvingSymlinksInPath.path;
    NSString *itemPath = [parentPath stringByAppendingPathComponent:url.lastPathComponent];
    NSString *prefix = [rootPath stringByAppendingString:@"/"];
    if (![itemPath hasPrefix:prefix]) {
        Fail(error, 42, [NSString stringWithFormat:@"Backup entry is outside its container: %@", itemPath]);
        return nil;
    }
    return [itemPath substringFromIndex:prefix.length];
}
typedef BOOL (^BackupEntryHandler)(NSURL *url, NSString *relative, NSDictionary *attributes, NSError **error);
static BOOL VisitIncludedEntries(NSURL *directory, NSURL *root, BackupEntryHandler handler, NSError **error) {
    NSFileManager *fm = NSFileManager.defaultManager;
    NSArray<NSURL *> *children = [fm contentsOfDirectoryAtURL:directory includingPropertiesForKeys:nil options:0 error:error];
    if (!children) return NO;
    for (NSURL *url in children) {
        @autoreleasepool {
            NSError *itemError = nil;
            NSString *relative = RelativeBackupPath(url, root, &itemError);
            if (!relative) { if (error) *error = itemError; return NO; }
            if (!BackupShouldIncludeRelativePath(relative)) continue;
            NSDictionary *attributes = [fm attributesOfItemAtPath:url.path error:&itemError];
            if (!attributes) { if (error) *error = itemError; return NO; }
            if (!handler(url, relative, attributes, &itemError)) {
                if (error) *error = itemError;
                return NO;
            }
            if ([attributes[NSFileType] isEqual:NSFileTypeDirectory] &&
                !VisitIncludedEntries(url, root, handler, error)) return NO;
        }
    }
    return YES;
}
static BOOL CopyIncluded(NSURL *source, NSURL *destination, unsigned long long *bytes, NSError **error) {
    NSFileManager *fm = NSFileManager.defaultManager;
    if (![fm createDirectoryAtURL:destination withIntermediateDirectories:YES attributes:@{NSFileProtectionKey:NSFileProtectionCompleteUntilFirstUserAuthentication} error:error]) return NO;
    __block unsigned long long total = 0;
    BOOL visited = VisitIncludedEntries(source, source, ^BOOL(NSURL *url, NSString *relative, NSDictionary *attributes, NSError **itemError) {
        NSString *type = attributes[NSFileType];
        NSURL *target = [destination URLByAppendingPathComponent:relative];
        if ([type isEqual:NSFileTypeDirectory]) {
            if (![fm createDirectoryAtURL:target withIntermediateDirectories:YES attributes:nil error:itemError]) return NO;
        } else if ([type isEqual:NSFileTypeRegular] || [type isEqual:NSFileTypeSymbolicLink]) {
            if (![fm createDirectoryAtURL:target.URLByDeletingLastPathComponent withIntermediateDirectories:YES attributes:nil error:itemError] ||
                ([fm fileExistsAtPath:target.path] && ![fm removeItemAtURL:target error:itemError]) ||
                ![fm copyItemAtURL:url toURL:target error:itemError]) return NO;
            if ([type isEqual:NSFileTypeRegular]) {
                NSDictionary *copied = [fm attributesOfItemAtPath:target.path error:itemError];
                if (!copied) return NO;
                if (![attributes[NSFileSize] isEqual:copied[NSFileSize]]) {
                    Fail(itemError, 4, [NSString stringWithFormat:@"Backup size mismatch: %@", relative]);
                    return NO;
                }
                total += [copied[NSFileSize] unsignedLongLongValue];
            }
        } else if ([type isEqual:NSFileTypeSocket]) {
            [[H2ConfigManager sharedManager] appendLog:[@"Backup: Skipping runtime entry: " stringByAppendingString:url.path]];
        } else {
            Fail(itemError, 40, [NSString stringWithFormat:@"Unsupported container entry: %@", url.path]);
            return NO;
        }
        return YES;
    }, error);
    if (!visited) return NO;
    if (bytes) *bytes += total;
    return YES;
}
static NSDictionary *ContentInventory(NSURL *root, NSError **error) {
    NSFileManager *fm = NSFileManager.defaultManager;
    BOOL directory = NO;
    if (![fm fileExistsAtPath:root.path isDirectory:&directory] || !directory) {
        Fail(error, 43, [@"Missing inventory directory: " stringByAppendingString:root.path]);
        return nil;
    }
    NSMutableDictionary *inventory = [NSMutableDictionary dictionary];
    BOOL visited = VisitIncludedEntries(root, root, ^BOOL(NSURL *url, NSString *relative, NSDictionary *attributes, NSError **itemError) {
        NSString *type = attributes[NSFileType];
        if ([type isEqual:NSFileTypeRegular]) {
            NSString *digest = FileDigest(url, itemError);
            if (!digest) return NO;
            inventory[relative] = @{ @"type":@"file", @"bytes":attributes[NSFileSize], @"sha256":digest };
        } else if ([type isEqual:NSFileTypeDirectory]) {
            inventory[relative] = @{ @"type":@"directory" };
        } else if ([type isEqual:NSFileTypeSymbolicLink]) {
            NSString *target = [fm destinationOfSymbolicLinkAtPath:url.path error:itemError];
            if (!target) return NO;
            inventory[relative] = @{ @"type":@"symlink", @"target":target };
        } else if (![type isEqual:NSFileTypeSocket]) {
            Fail(itemError, 40, [@"Unsupported inventory entry: " stringByAppendingString:url.path]);
            return NO;
        }
        return YES;
    }, error);
    return visited ? inventory : nil;
}
static BOOL VerifyContent(NSURL *root, NSDictionary *expected, BOOL allowRetainedDirectories, NSError **error) {
    NSDictionary *actual = ContentInventory(root, error);
    if (!actual) return NO;
    NSMutableSet *paths = [NSMutableSet setWithArray:expected.allKeys];
    [paths addObjectsFromArray:actual.allKeys];
    for (NSString *path in [[paths allObjects] sortedArrayUsingSelector:@selector(compare:)]) {
        // Cleanup intentionally retains top-level directory inodes, even when absent from the snapshot.
        if (allowRetainedDirectories && !expected[path] && ![path containsString:@"/"] &&
            [actual[path][@"type"] isEqual:@"directory"]) continue;
        if (![expected[path] isEqual:actual[path]]) {
            NSString *message = [NSString stringWithFormat:@"Content verification failed (missing, changed or unexpected): %@/%@", root.path, path];
            [[H2ConfigManager sharedManager] appendLog:message];
            return Fail(error, 44, message);
        }
    }
    return YES;
}
static void LogPreferences(NSURL *root, NSString *phase) {
    NSFileManager *fm = NSFileManager.defaultManager;
    H2ConfigManager *logger = [H2ConfigManager sharedManager];
    for (NSString *relative in @[@"Library", @"Library/Preferences"]) {
        NSURL *url = [root URLByAppendingPathComponent:relative];
        NSError *failure = nil;
        NSDictionary *attributes = [fm attributesOfItemAtPath:url.path error:&failure];
        if (!attributes) {
            BOOL missing = [failure.domain isEqual:NSCocoaErrorDomain] &&
                (failure.code == NSFileNoSuchFileError || failure.code == NSFileReadNoSuchFileError);
            [logger appendLog:[NSString stringWithFormat:@"Preferences diagnostic: phase=%@, root=%@, path=%@, status=%@, error=%@", phase, root.path, relative, missing ? @"missing" : @"error", failure.localizedDescription]];
            return;
        }
        NSString *type = attributes[NSFileType];
        [logger appendLog:[NSString stringWithFormat:@"Preferences diagnostic: phase=%@, root=%@, path=%@, type=%@, included=%@", phase, root.path, relative, type, BackupShouldIncludeRelativePath(relative) ? @"YES" : @"NO"]];
        if ([type isEqual:NSFileTypeSymbolicLink]) {
            NSString *target = [fm destinationOfSymbolicLinkAtPath:url.path error:&failure];
            [logger appendLog:[NSString stringWithFormat:@"Preferences diagnostic: phase=%@, path=%@, symlink target=%@, error=%@", phase, relative, target, failure.localizedDescription]];
            return;
        }
        if (![type isEqual:NSFileTypeDirectory]) return;
        NSArray<NSString *> *children = [fm contentsOfDirectoryAtPath:url.path error:&failure];
        if (!children) {
            [logger appendLog:[NSString stringWithFormat:@"Preferences diagnostic: phase=%@, path=%@, enumeration error=%@", phase, relative, failure.localizedDescription]];
            return;
        }
        [logger appendLog:[NSString stringWithFormat:@"Preferences diagnostic: phase=%@, path=%@, children=%lu", phase, relative, (unsigned long)children.count]];
        for (NSString *name in [children sortedArrayUsingSelector:@selector(compare:)]) {
            NSString *path = [relative stringByAppendingPathComponent:name];
            BOOL included = BackupShouldIncludeRelativePath(path);
            if ([relative isEqual:@"Library/Preferences"] || !included) {
                NSDictionary *entry = [fm attributesOfItemAtPath:[root.path stringByAppendingPathComponent:path] error:&failure];
                [logger appendLog:[NSString stringWithFormat:@"Preferences diagnostic entry: phase=%@, path=%@, type=%@, bytes=%@, included=%@, error=%@", phase, path, entry[NSFileType], entry[NSFileSize], included ? @"YES" : @"NO", failure.localizedDescription]];
            }
        }
    }
}
static NSDictionary *CopyVerified(NSURL *source, NSURL *destination, unsigned long long *bytes, BOOL restoring, NSError **error) {
    LogPreferences(source, restoring ? @"restore/payload" : @"backup/live");
    NSDictionary *inventory = ContentInventory(source, error);
    if (!inventory || !CopyIncluded(source, destination, bytes, error) || !VerifyContent(destination, inventory, restoring, error)) return nil;
    LogPreferences(destination, restoring ? @"restore/live" : @"backup/payload");
    return inventory;
}
static void LogStateFiles(NSString *slot, NSString *bundleID, NSString *scope, NSDictionary *inventory) {
    NSUInteger matched = 0;
    for (NSString *path in [inventory.allKeys sortedArrayUsingSelector:@selector(compare:)]) {
        NSDictionary *entry = inventory[path];
        NSString *lower = path.lowercaseString;
        if (![entry[@"type"] isEqual:@"file"] ||
            (![lower containsString:@"mmkv"] && ![lower hasSuffix:@".crc"] &&
             ![lower hasPrefix:@"library/preferences/"])) continue;
        matched++;
        [[H2ConfigManager sharedManager] appendLog:[NSString stringWithFormat:@"Backup state file: slot=%@, bundle=%@, scope=%@, path=%@, bytes=%@, sha256=%@", slot, bundleID, scope, path, entry[@"bytes"], entry[@"sha256"]]];
    }
    [[H2ConfigManager sharedManager] appendLog:[NSString stringWithFormat:@"Backup state inventory: slot=%@, bundle=%@, scope=%@, matched files=%lu, total entries=%lu", slot, bundleID, scope, (unsigned long)matched, (unsigned long)inventory.count]];
}
static BOOL CleanIncluded(NSURL *container, NSError **error) {
    NSFileManager *fm = NSFileManager.defaultManager;
    NSArray<NSURL *> *children = [fm contentsOfDirectoryAtURL:container includingPropertiesForKeys:nil options:0 error:error];
    if (!children) return NO;
    for (NSURL *child in children) {
        if (!BackupShouldIncludeRelativePath(child.lastPathComponent)) continue;
        NSDictionary *attributes = [fm attributesOfItemAtPath:child.path error:error];
        if (!attributes) return NO;
        if ([attributes[NSFileType] isEqual:NSFileTypeDirectory]) {
            NSArray<NSURL *> *contents = [fm contentsOfDirectoryAtURL:child includingPropertiesForKeys:nil options:0 error:error];
            if (!contents) return NO;
            for (NSURL *item in contents) {
                if (![fm removeItemAtURL:item error:error]) return NO;
            }
        } else if (![fm removeItemAtURL:child error:error]) return NO;
    }
    return YES;
}

@implementation H2AppDataBackupService
+ (NSArray<NSDictionary *> *)backupAndCleanBundleIDs:(NSArray<NSString *> *)bundleIDs profileID:(NSString *)profileID progress:(AppDataProgressBlock)progress error:(NSError **)error {
    if (!BackupSafeComponent(profileID)) { Fail(error, 1, @"Profile ID không hợp lệ."); return nil; }
    NSFileManager *fm = NSFileManager.defaultManager;
    H2AppContainerResolver *resolver = [H2AppContainerResolver new];
    H2AppProcessController *process = [H2AppProcessController new];
    NSURL *transaction = [NSURL fileURLWithPath:[Root() stringByAppendingPathComponent:profileID] isDirectory:YES];
    if ([fm fileExistsAtPath:transaction.path]) { Fail(error, 2, @"Backup profile đã tồn tại."); return nil; }
    if (![fm createDirectoryAtURL:transaction withIntermediateDirectories:YES attributes:nil error:error]) return nil;
    NSMutableArray *records = [NSMutableArray array];
    NSMutableArray *prepared = [NSMutableArray array];
    BOOL cleanupStarted = NO;
    @try {
        for (NSString *bundleID in bundleIDs) {
            if (!BackupSafeComponent(bundleID)) { Fail(error, 3, @"Bundle ID không hợp lệ."); goto failed; }
            ReportBackupProgress(progress, [NSString stringWithFormat:@"Đang đóng %@…", bundleID]);
            if (![process terminateAndWaitForBundleID:bundleID timeout:AppQuiescenceTimeout error:error]) goto failed;
            NSURL *container = [resolver dataContainerURLForBundleID:bundleID error:error];
            if (!container) goto failed;
            NSDictionary *groups = [resolver appGroupContainerURLsForBundleID:bundleID error:error];
            if (!groups) goto failed;
            NSURL *app = [transaction URLByAppendingPathComponent:bundleID isDirectory:YES];
            unsigned long long bytes = 0;
            ReportBackupProgress(progress, [NSString stringWithFormat:@"Đang backup %@…", bundleID]);
            NSDictionary *inventory = CopyVerified(container, [app URLByAppendingPathComponent:@"payload"], &bytes, NO, error);
            if (!inventory) goto failed;
            NSMutableDictionary *groupInventories = [NSMutableDictionary dictionary];
            for (NSString *groupID in groups) {
                NSURL *target = [[app URLByAppendingPathComponent:@"groupPayloads"] URLByAppendingPathComponent:groupID];
                NSDictionary *groupInventory = CopyVerified(groups[groupID], target, &bytes, NO, error);
                if (!groupInventory) goto failed;
                groupInventories[groupID] = groupInventory;
            }
            NSDictionary *manifest = @{ @"bundleID":bundleID, @"bytes":@(bytes), @"createdAt":NSDate.date, @"groupIDs":groups.allKeys, @"contentInventory":inventory, @"groupInventories":groupInventories };
            NSError *serializationError = nil;
            NSData *manifestData = [NSPropertyListSerialization dataWithPropertyList:manifest
                                                                              format:NSPropertyListBinaryFormat_v1_0
                                                                             options:0
                                                                               error:&serializationError];
            if (!manifestData) {
                NSString *message = [NSString stringWithFormat:@"Could not serialize backup manifest: %@ (domain=%@, code=%ld)",
                                     serializationError.localizedDescription, serializationError.domain, (long)serializationError.code];
                NSMutableDictionary *userInfo = [@{NSLocalizedDescriptionKey:message} mutableCopy];
                if (serializationError) userInfo[NSUnderlyingErrorKey] = serializationError;
                if (error) *error = [NSError errorWithDomain:BackupErrorDomain code:45 userInfo:userInfo];
                goto failed;
            }
            NSURL *manifestURL = [app URLByAppendingPathComponent:@"manifest.plist"];
            NSError *manifestWriteError = nil;
            if (![manifestData writeToURL:manifestURL options:NSDataWritingAtomic error:&manifestWriteError]) {
                NSError *underlyingWriteError = manifestWriteError.userInfo[NSUnderlyingErrorKey];
                NSString *underlyingDetails = underlyingWriteError
                    ? [NSString stringWithFormat:@"%@ (domain=%@, code=%ld)", underlyingWriteError.localizedDescription,
                       underlyingWriteError.domain, (long)underlyingWriteError.code]
                    : @"none";
                NSString *message = [NSString stringWithFormat:@"Could not write backup manifest %@: %@ (domain=%@, code=%ld; underlying=%@)",
                                     manifestURL.path, manifestWriteError.localizedDescription, manifestWriteError.domain,
                                     (long)manifestWriteError.code, underlyingDetails];
                NSMutableDictionary *userInfo = [@{NSLocalizedDescriptionKey:message} mutableCopy];
                if (manifestWriteError) userInfo[NSUnderlyingErrorKey] = manifestWriteError;
                if (error) *error = [NSError errorWithDomain:BackupErrorDomain code:46 userInfo:userInfo];
                goto failed;
            }
            LogStateFiles(profileID, bundleID, @"main", inventory);
            for (NSString *groupID in groupInventories) LogStateFiles(profileID, bundleID, groupID, groupInventories[groupID]);
            ReportBackupProgress(progress, [NSString stringWithFormat:@"Verified snapshot %@ / %@: %lu main entries, %lu App Groups", profileID, bundleID, (unsigned long)inventory.count, (unsigned long)groups.count]);
            [records addObject:@{ @"bundleID":bundleID, @"bytes":@(bytes), @"createdAt":manifest[@"createdAt"], @"groupIDs":groups.allKeys }];
            [prepared addObject:@{ @"bundleID":bundleID, @"container":container, @"groups":groups }];
        }
        if (![@{ @"state":@"cleanupStarted", @"profileID":profileID } writeToURL:[transaction URLByAppendingPathComponent:@"journal.plist"] error:error]) goto failed;
        cleanupStarted = YES;
        for (NSDictionary *item in prepared) {
            ReportBackupProgress(progress, [NSString stringWithFormat:@"Đang làm sạch %@…", item[@"bundleID"]]);
            if (!CleanIncluded(item[@"container"], error)) goto failed;
            for (NSURL *group in [item[@"groups"] allValues]) if (!CleanIncluded(group, error)) goto failed;
        }
        if (![@{ @"state":@"cleaned", @"profileID":profileID } writeToURL:[transaction URLByAppendingPathComponent:@"journal.plist"] error:error]) goto failed;
        return records;
    } @catch (NSException *exception) {
        Fail(error, 31, [NSString stringWithFormat:@"Native backup exception (%@): %@", exception.name, exception.reason]);
    }
failed:
    if (cleanupStarted) {
        NSError *rollbackError = nil;
        if (![self rollbackProfileID:profileID error:&rollbackError]) {
            SetFailureMessage(nil, rollbackError, @"Không thể phục hồi staging; giữ snapshot để khôi phục.");
        }
    } else {
        NSError *removeError = nil;
        if (![fm removeItemAtURL:transaction error:&removeError]) SetFailureMessage(nil, removeError, @"Không thể xóa staging lỗi.");
    }
    return nil;
}
+ (BOOL)rollbackProfileID:(NSString *)profileID error:(NSError **)error {
    if (!BackupSafeComponent(profileID)) return Fail(error, 1, @"Profile ID không hợp lệ.");
    NSURL *root = [NSURL fileURLWithPath:[Root() stringByAppendingPathComponent:profileID] isDirectory:YES];
    NSFileManager *fm = NSFileManager.defaultManager;
    H2AppContainerResolver *resolver = [H2AppContainerResolver new];
    H2AppProcessController *process = [H2AppProcessController new];
    NSArray<NSURL *> *apps = [fm contentsOfDirectoryAtURL:root includingPropertiesForKeys:nil options:0 error:error];
    if (!apps) return NO;
    for (NSURL *app in apps) {
        if ([app.lastPathComponent isEqual:@"journal.plist"]) continue;
        NSURL *payload = [app URLByAppendingPathComponent:@"payload"];
        BOOL directory = NO;
        if (![fm fileExistsAtPath:payload.path isDirectory:&directory] || !directory) continue;
        NSDictionary *manifest = [NSDictionary dictionaryWithContentsOfURL:[app URLByAppendingPathComponent:@"manifest.plist"] error:error];
        if (!manifest) return NO;
        if (manifest[@"contentInventory"]) LogStateFiles(profileID, app.lastPathComponent, @"restore/main", manifest[@"contentInventory"]);
        if (manifest[@"contentInventory"] && !VerifyContent(payload, manifest[@"contentInventory"], NO, error)) return NO;
        for (NSString *groupID in manifest[@"groupIDs"] ?: @[]) {
            NSDictionary *expected = manifest[@"groupInventories"][groupID];
            if (expected) LogStateFiles(profileID, app.lastPathComponent, [@"restore/" stringByAppendingString:groupID], expected);
            NSURL *groupPayload = [[app URLByAppendingPathComponent:@"groupPayloads"] URLByAppendingPathComponent:groupID];
            if (expected && !VerifyContent(groupPayload, expected, NO, error)) return NO;
        }
        if (!manifest[@"contentInventory"]) [[H2ConfigManager sharedManager] appendLog:@"Backup: Legacy snapshot has no original content hashes; verifying against its current payload only."];
        if (![process terminateAndWaitForBundleID:app.lastPathComponent timeout:AppQuiescenceTimeout error:error]) return NO;
        NSURL *container = [resolver dataContainerURLForBundleID:app.lastPathComponent error:error];
        if (!container) return NO;
        NSDictionary *groups = [resolver appGroupContainerURLsForBundleID:app.lastPathComponent error:error];
        if (!groups) return NO;
        if (!CleanIncluded(container, error) || !CopyVerified(payload, container, NULL, YES, error)) return NO;
        for (NSString *groupID in manifest[@"groupIDs"] ?: @[]) {
            NSURL *groupPayload = [[app URLByAppendingPathComponent:@"groupPayloads"] URLByAppendingPathComponent:groupID];
            if (!groups[groupID] || ![fm fileExistsAtPath:groupPayload.path isDirectory:&directory] || !directory) return Fail(error, 5, @"Thiếu dữ liệu App Group trong snapshot.");
            if (!CleanIncluded(groups[groupID], error) || !CopyVerified(groupPayload, groups[groupID], NULL, YES, error)) return NO;
        }
        // Read legacy extension snapshots without adding extensions to new lightweight backups.
        if ([manifest[@"extensionIDs"] count]) {
            NSDictionary *extensions = [resolver extensionDataContainerURLsForBundleID:app.lastPathComponent error:error];
            if (!extensions) return NO;
            for (NSString *extensionID in manifest[@"extensionIDs"]) {
                NSURL *extensionPayload = [[app URLByAppendingPathComponent:@"extensionPayloads"] URLByAppendingPathComponent:extensionID];
                if (!extensions[extensionID] || ![fm fileExistsAtPath:extensionPayload.path isDirectory:&directory] || !directory) return Fail(error, 6, @"Thiếu dữ liệu extension trong snapshot.");
                if (!CleanIncluded(extensions[extensionID], error) || !CopyVerified(extensionPayload, extensions[extensionID], NULL, YES, error)) return NO;
            }
        }
        [[H2ConfigManager sharedManager] appendLog:[NSString stringWithFormat:@"Backup: Restore content verified before app launch: %@ / %@", profileID, app.lastPathComponent]];
    }
    NSURL *journal = [root URLByAppendingPathComponent:@"journal.plist"];
    return ![fm fileExistsAtPath:journal.path] || [fm removeItemAtURL:journal error:error];
}
+ (BOOL)finishProfileID:(NSString *)profileID error:(NSError **)error {
    NSURL *journal = [NSURL fileURLWithPath:[[Root() stringByAppendingPathComponent:profileID] stringByAppendingPathComponent:@"journal.plist"]];
    return [@{ @"state":@"activated" } writeToURL:journal error:error];
}
+ (BOOL)hasBackupForProfileID:(NSString *)profileID {
    if (!BackupSafeComponent(profileID)) return NO;
    BOOL directory = NO;
    return [NSFileManager.defaultManager fileExistsAtPath:[Root() stringByAppendingPathComponent:profileID] isDirectory:&directory] && directory;
}
+ (BOOL)promoteBackupFromProfileID:(NSString *)sourceProfileID toProfileID:(NSString *)destinationProfileID error:(NSError **)error {
    if (!BackupSafeComponent(sourceProfileID) || !BackupSafeComponent(destinationProfileID) || [sourceProfileID isEqual:destinationProfileID]) return Fail(error, 9, @"Profile backup slot không hợp lệ.");
    NSFileManager *fm = NSFileManager.defaultManager;
    NSURL *root = [NSURL fileURLWithPath:Root() isDirectory:YES];
    NSURL *source = [root URLByAppendingPathComponent:sourceProfileID];
    NSURL *destination = [root URLByAppendingPathComponent:destinationProfileID];
    if (![fm fileExistsAtPath:source.path]) return Fail(error, 10, @"Không tìm thấy staging backup.");
    NSURL *previous = [root URLByAppendingPathComponent:[NSString stringWithFormat:@"%@.previous.%@", destinationProfileID, NSUUID.UUID.UUIDString]];
    BOOL hadDestination = [fm fileExistsAtPath:destination.path];
    if (hadDestination && ![fm moveItemAtURL:destination toURL:previous error:error]) return NO;
    if (![fm moveItemAtURL:source toURL:destination error:error]) {
        NSError *restoreError = nil;
        if (hadDestination && ![fm moveItemAtURL:previous toURL:destination error:&restoreError]) SetFailureMessage(nil, restoreError, @"Không thể phục hồi slot backup trước.");
        return NO;
    }
    NSError *removeError = nil;
    if (hadDestination && ![fm removeItemAtURL:previous error:&removeError]) SetFailureMessage(nil, removeError, @"Không thể xóa snapshot cũ.");
    [[H2ConfigManager sharedManager] appendLog:[NSString stringWithFormat:@"Backup slot promoted: staging=%@ -> profile slot=%@", sourceProfileID, destinationProfileID]];
    return YES;
}
+ (BOOL)deleteBackupForProfileID:(NSString *)profileID error:(NSError **)error {
    if (!BackupSafeComponent(profileID)) return Fail(error, 8, @"Profile ID không hợp lệ.");
    NSString *path = [Root() stringByAppendingPathComponent:profileID];
    return ![NSFileManager.defaultManager fileExistsAtPath:path] || [NSFileManager.defaultManager removeItemAtPath:path error:error];
}
+ (BOOL)recoverIfNeeded:(NSError **)error {
    NSArray *directories = [NSFileManager.defaultManager contentsOfDirectoryAtPath:Root() error:error];
    if (!directories) return ![NSFileManager.defaultManager fileExistsAtPath:Root()];
    for (NSString *name in directories) {
        NSDictionary *journal = [NSDictionary dictionaryWithContentsOfFile:[[Root() stringByAppendingPathComponent:name] stringByAppendingPathComponent:@"journal.plist"]];
        if (journal && ![journal[@"state"] isEqual:@"activated"] && ![self rollbackProfileID:name error:error]) return NO;
    }
    return YES;
}
+ (NSArray<NSDictionary *> *)backupAndCleanBundleIDs:(NSArray<NSString *> *)bundleIDs profileID:(NSString *)profileID progress:(AppDataProgressBlock)progress failureMessage:(NSString **)failureMessage {
    @try {
        NSError *nativeError = nil;
        NSArray *records = [self backupAndCleanBundleIDs:bundleIDs profileID:profileID progress:progress error:&nativeError];
        if (!records) SetFailureMessage(failureMessage, nativeError, @"Không thể backup dữ liệu ứng dụng.");
        return records;
    } @catch (NSException *exception) {
        [[H2ConfigManager sharedManager] appendLog:[@"Backup exception: " stringByAppendingString:exception.reason ?: exception.name]];
        if (failureMessage) *failureMessage = exception.reason ?: exception.name;
        return nil;
    }
}
+ (BOOL)rollbackProfileID:(NSString *)profileID failureMessage:(NSString **)failureMessage {
    @try {
        NSError *nativeError = nil;
        BOOL success = [self rollbackProfileID:profileID error:&nativeError];
        if (!success) SetFailureMessage(failureMessage, nativeError, @"Không thể khôi phục dữ liệu profile.");
        return success;
    } @catch (NSException *exception) {
        [[H2ConfigManager sharedManager] appendLog:[@"Restore exception: " stringByAppendingString:exception.reason ?: exception.name]];
        if (failureMessage) *failureMessage = exception.reason ?: exception.name;
        return NO;
    }
}
+ (BOOL)finishProfileID:(NSString *)profileID failureMessage:(NSString **)failureMessage {
    NSError *nativeError = nil;
    BOOL success = [self finishProfileID:profileID error:&nativeError];
    if (!success) SetFailureMessage(failureMessage, nativeError, @"Không thể hoàn tất snapshot profile.");
    return success;
}
+ (BOOL)promoteBackupFromProfileID:(NSString *)sourceProfileID toProfileID:(NSString *)destinationProfileID failureMessage:(NSString **)failureMessage {
    NSError *nativeError = nil;
    BOOL success = [self promoteBackupFromProfileID:sourceProfileID toProfileID:destinationProfileID error:&nativeError];
    if (!success) SetFailureMessage(failureMessage, nativeError, @"Không thể lưu snapshot vào profile.");
    return success;
}
+ (BOOL)deleteBackupForProfileID:(NSString *)profileID failureMessage:(NSString **)failureMessage {
    NSError *nativeError = nil;
    BOOL success = [self deleteBackupForProfileID:profileID error:&nativeError];
    if (!success) SetFailureMessage(failureMessage, nativeError, @"Không thể xóa snapshot profile.");
    return success;
}
@end
