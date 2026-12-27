#import "ProbeInjector.h"
#import <objc/runtime.h>
#import <XCTest/XCTest.h>

@interface NSObject (ProbePrivateSelectors)
- (id)initForTouchAtPoint:(CGPoint)p offset:(double)t;
- (id)initWithName:(NSString *)name interfaceOrientation:(NSInteger)orientation;
- (void)moveToPoint:(CGPoint)p atOffset:(double)t;
- (void)liftUpAtOffset:(double)t;
- (void)addPointerEventPath:(id)path;
- (id)eventSynthesizer;
- (void)synthesizeEvent:(id)record completion:(void (^)(BOOL, NSError *))completion;
@end

static NSArray *ProbeMethods(Class cls) {
    unsigned count = 0; Method *methods = class_copyMethodList(cls, &count);
    NSMutableArray *names = [NSMutableArray array];
    for (unsigned i = 0; i < count; i++) {
        NSString *name = NSStringFromSelector(method_getName(methods[i]));
        if ([name.lowercaseString containsString:@"continu"] || [name.lowercaseString containsString:@"synth"] || [name.lowercaseString containsString:@"pointer"] || [name.lowercaseString containsString:@"touch"]) [names addObject:name];
    }
    free(methods); return names;
}
static NSError *ProbeFailure(NSString *message) { return [NSError errorWithDomain:@"H2EventProbe" code:1 userInfo:@{NSLocalizedDescriptionKey:message}]; }

@implementation ProbeInjector {
    id _retainedPath;
}
+ (NSDictionary *)capabilities {
    Class path = NSClassFromString(@"XCPointerEventPath"), record = NSClassFromString(@"XCSynthesizedEventRecord");
    id device = XCUIDevice.sharedDevice;
    BOOL getter = [device respondsToSelector:@selector(eventSynthesizer)];
    id synth = getter ? [device eventSynthesizer] : nil;
    return @{@"os":UIDevice.currentDevice.systemVersion, @"pathClass":@(path != Nil), @"recordClass":@(record != Nil),
             @"eventSynthesizer":@([synth respondsToSelector:@selector(synthesizeEvent:completion:)]),
             @"pathMethods":ProbeMethods(path), @"synthMethods":ProbeMethods([synth class]),
             @"daemonMethods":ProbeMethods(NSClassFromString(@"XCTRunnerDaemonSession")),
             @"liveTouchProven":@NO};
}
- (void)submit:(NSString *)phase mode:(NSString *)mode from:(CGPoint)from to:(CGPoint)to completion:(void (^)(NSError *))completion {
    @try {
        Class cls = NSClassFromString(@"XCPointerEventPath"), recordClass = NSClassFromString(@"XCSynthesizedEventRecord");
        if (!cls || !recordClass || ![cls instancesRespondToSelector:@selector(initForTouchAtPoint:offset:)] || ![recordClass instancesRespondToSelector:@selector(initWithName:interfaceOrientation:)]) { completion(ProbeFailure(@"Missing runtime path/record initializer; no guessed ABI fallback")); return; }
        id device = XCUIDevice.sharedDevice;
        id synth = [device respondsToSelector:@selector(eventSynthesizer)] ? [device eventSynthesizer] : nil;
        if (![synth respondsToSelector:@selector(synthesizeEvent:completion:)]) { completion(ProbeFailure(@"Missing eventSynthesizer synthesizeEvent:completion:")); return; }
        BOOL baseline = [phase isEqualToString:@"baseline"];
        BOOL retained = [mode isEqualToString:@"retained-suffix"];
        id path;
        if (!baseline && retained && ![phase isEqualToString:@"down"]) {
            path = _retainedPath;
            if (!path) { completion(ProbeFailure(@"No retained pointer path")); return; }
            if ([path respondsToSelector:NSSelectorFromString(@"setImmutable:")]) [path setValue:@NO forKey:@"immutable"];
            [path setValue:[NSMutableArray array] forKey:@"_pointerEvents"];
        } else {
            path = [[cls alloc] initForTouchAtPoint:from offset:0];
            if ([path respondsToSelector:NSSelectorFromString(@"setIndex:")]) [path setValue:@0 forKey:@"index"];
        }
        if (baseline) {
            [path moveToPoint:to atOffset:0.25];
            [path moveToPoint:from atOffset:0.50];
            [path liftUpAtOffset:0.65];
        } else {
            [path moveToPoint:to atOffset:0.02];
            if ([phase isEqualToString:@"up"]) [path liftUpAtOffset:0.04];
            if (!retained && ![phase isEqualToString:@"down"]) {
                NSArray *events = [path valueForKey:@"pointerEvents"];
                if (events.count < 2) { completion(ProbeFailure(@"No readable pointer event suffix")); return; }
                NSMutableArray *suffix = [events mutableCopy]; [suffix removeObjectAtIndex:0];
                [path setValue:suffix forKey:@"_pointerEvents"];
            }
        }
        if (!baseline && retained) _retainedPath = path;
        id record = [[recordClass alloc] initWithName:@"H2 Event Synthesis feasibility probe" interfaceOrientation:UIInterfaceOrientationPortrait];
        [record addPointerEventPath:path];
        // Submission/callback success is not a contact-continuity result.
        [synth synthesizeEvent:record completion:^(BOOL result, NSError *error) {
            completion(error ?: (result ? nil : ProbeFailure(@"Synthesizer returned false")));
        }];
        if ([phase isEqualToString:@"up"]) _retainedPath = nil;
    } @catch (NSException *exception) { completion(ProbeFailure(exception.reason ?: @"Private API rejected experiment")); }
}
@end
