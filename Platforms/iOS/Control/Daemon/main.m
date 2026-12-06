#import <Foundation/Foundation.h>
#import "H2ControlServer.h"

int main(void) {
    @autoreleasepool {
        H2ControlServer *server = [[H2ControlServer alloc] initWithPort:29482];
        if (![server run]) {
            NSLog(@"H2Control: cannot listen on port 29482");
            return 1;
        }
    }
    return 0;
}
