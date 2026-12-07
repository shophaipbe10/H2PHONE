#import <Foundation/Foundation.h>

NS_ASSUME_NONNULL_BEGIN

typedef void (^AppDataProgressBlock)(NSString *message);

@interface H2AppDataBackupService : NSObject
+ (NSArray<NSDictionary *> * _Nullable)backupAndCleanBundleIDs:(NSArray<NSString *> *)bundleIDs
                                                    profileID:(NSString *)profileID
                                                     progress:(AppDataProgressBlock _Nullable)progress
                                                        error:(NSError **)error;
+ (BOOL)rollbackProfileID:(NSString *)profileID error:(NSError **)error;
+ (BOOL)finishProfileID:(NSString *)profileID error:(NSError **)error;
+ (BOOL)hasBackupForProfileID:(NSString *)profileID;
+ (BOOL)promoteBackupFromProfileID:(NSString *)sourceProfileID
                        toProfileID:(NSString *)destinationProfileID
                              error:(NSError **)error;
+ (BOOL)deleteBackupForProfileID:(NSString *)profileID error:(NSError **)error;
+ (BOOL)recoverIfNeeded:(NSError **)error;
+ (NSArray<NSDictionary *> * _Nullable)backupAndCleanBundleIDs:(NSArray<NSString *> *)bundleIDs
                                                    profileID:(NSString *)profileID
                                                     progress:(AppDataProgressBlock _Nullable)progress
                                               failureMessage:(NSString * _Nullable * _Nullable)failureMessage;
+ (BOOL)rollbackProfileID:(NSString *)profileID failureMessage:(NSString * _Nullable * _Nullable)failureMessage;
+ (BOOL)finishProfileID:(NSString *)profileID failureMessage:(NSString * _Nullable * _Nullable)failureMessage;
+ (BOOL)promoteBackupFromProfileID:(NSString *)sourceProfileID
                        toProfileID:(NSString *)destinationProfileID
                     failureMessage:(NSString * _Nullable * _Nullable)failureMessage;
+ (BOOL)deleteBackupForProfileID:(NSString *)profileID failureMessage:(NSString * _Nullable * _Nullable)failureMessage;
@end

NS_ASSUME_NONNULL_END
