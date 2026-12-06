#import <Foundation/Foundation.h>
#import "H2ControlServer.h"
#import <stdlib.h>

int main(void) {
    @autoreleasepool {
        H2ControlServer *server = [[H2ControlServer alloc] initWithPort:29482];
        dispatch_async(dispatch_get_global_queue(QOS_CLASS_USER_INITIATED, 0), ^{
            if (![server run]) {
                NSLog(@"H2Control: cannot listen on port 29482");
                exit(1);
            }
        });
        // UIKit screenshot and drawing APIs must run on the main thread. Keep
        // its run loop free while the socket accept loop runs in background.
        [[NSRunLoop mainRunLoop] run];
    }
    return 0;
}
