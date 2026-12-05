#import <Foundation/Foundation.h>

NS_ASSUME_NONNULL_BEGIN

typedef NS_ENUM(NSInteger, BackupPhase) {
    BackupPhasePreparing,
    BackupPhaseClosingApps,
    BackupPhaseBackingUp,
    BackupPhaseVerifying,
    BackupPhaseCleaning,
    BackupPhaseActivatingProfile,
    BackupPhaseRollingBack,
    BackupPhaseRecovering,
};

FOUNDATION_EXPORT NSErrorDomain const BackupErrorDomain;

FOUNDATION_EXPORT BOOL BackupIsEligibleApplication(NSString * _Nullable bundleID,
                                                      NSString * _Nullable applicationType);
FOUNDATION_EXPORT BOOL BackupSafeComponent(NSString * _Nullable component);

// Evaluate the original relative path before joining it to the container root.
FOUNDATION_EXPORT BOOL BackupShouldIncludeRelativePath(NSString * _Nullable relativePath);

NS_ASSUME_NONNULL_END
