#import "TouchInjector.h"
#import <objc/message.h>

@interface NSObject (H2PrivateXCTest)
+ (id)sharedSession;
- (id)daemonProxy;
- (id)initForTouchAtPoint:(CGPoint)point offset:(double)offset;
- (id)initWithName:(NSString *)name interfaceOrientation:(NSInteger)orientation;
- (void)moveToPoint:(CGPoint)point atOffset:(double)offset;
- (void)liftUpAtOffset:(double)offset;
- (void)addPointerEventPath:(id)path;
- (void)_XCT_synthesizeEvent:(id)record completion:(void (^)(NSError *error))completion;
@end

@implementation H2TouchInjector
+ (BOOL)available {
    return NSClassFromString(@"XCPointerEventPath") && NSClassFromString(@"XCSynthesizedEventRecord")
        && [NSClassFromString(@"XCTRunnerDaemonSession") respondsToSelector:@selector(sharedSession)];
}
- (void)submitPhase:(NSString *)phase from:(CGPoint)from to:(CGPoint)to completion:(void (^)(NSError *))completion {
    @try {
        if (![H2TouchInjector available]) @throw [NSException exceptionWithName:@"Unsupported" reason:@"XCTest private event API không có trên iOS này" userInfo:nil];
        id path = [[NSClassFromString(@"XCPointerEventPath") alloc] initForTouchAtPoint:from offset:0];
        [path setValue:@0 forKey:@"index"];
        [path moveToPoint:to atOffset:0.001];
        if ([phase isEqualToString:@"up"] || [phase isEqualToString:@"cancel"]) [path liftUpAtOffset:0.002];
        if (![phase isEqualToString:@"down"]) {
            // Do not insert a fresh DOWN on each MOVE. This is precisely the
            // continuation behavior to verify on real devices before claiming live input.
            NSArray *events = [path valueForKey:@"pointerEvents"];
            if (events.count < 2) @throw [NSException exceptionWithName:@"Unsupported" reason:@"Không đọc được pointer event path" userInfo:nil];
            NSMutableArray *continuation = [events mutableCopy]; [continuation removeObjectAtIndex:0];
            [path setValue:continuation forKey:@"_pointerEvents"];
        }
        id record = [[NSClassFromString(@"XCSynthesizedEventRecord") alloc] initWithName:@"H2 live-contact experiment" interfaceOrientation:UIInterfaceOrientationPortrait];
        [record addPointerEventPath:path];
        id proxy = [[NSClassFromString(@"XCTRunnerDaemonSession") sharedSession] daemonProxy];
        if (![proxy respondsToSelector:@selector(_XCT_synthesizeEvent:completion:)]) @throw [NSException exceptionWithName:@"Unsupported" reason:@"XCTest daemon không hỗ trợ synthesize" userInfo:nil];
        [proxy _XCT_synthesizeEvent:record completion:completion];
    } @catch (NSException *exception) {
        completion([NSError errorWithDomain:@"H2LiveTouch" code:1 userInfo:@{NSLocalizedDescriptionKey:exception.reason ?: @"XCTest continuation không được hỗ trợ"}]);
    }
}
@end
