#import "H2VideoEncoder.h"
#import <signal.h>
#import <unistd.h>

int main(int argc, char **argv) {
    @autoreleasepool {
        signal(SIGPIPE, SIG_IGN);
        NSInteger fps = argc > 1 ? MAX(1, MIN(60, atoi(argv[1]))) : 30;
        NSInteger bitrate = argc > 2 ? MAX(250000, atoi(argv[2])) : 4000000;
        H2VideoEncoder *encoder = [[H2VideoEncoder alloc] initWithOutputDescriptor:STDOUT_FILENO framesPerSecond:fps bitrate:bitrate];
        NSString *error = nil;
        if (![encoder runWithError:&error]) {
            NSLog(@"H2VideoWorker: %@", error ?: @"encoder failed");
            return 1;
        }
        return 0;
    }
}
