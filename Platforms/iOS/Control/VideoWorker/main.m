#import "H2VideoEncoder.h"

int main(int argc, char **argv) {
    @autoreleasepool {
        if (argc < 2) return 64;
        NSString *path = [NSString stringWithUTF8String:argv[1]];
        NSInteger fps = argc > 2 ? MAX(1, MIN(60, atoi(argv[2]))) : 30;
        NSInteger bitrate = argc > 3 ? MAX(250000, atoi(argv[3])) : 4000000;
        H2VideoEncoder *encoder = [[H2VideoEncoder alloc] initWithOutputPath:path framesPerSecond:fps bitrate:bitrate];
        NSString *error = nil;
        if (![encoder runWithError:&error]) {
            NSLog(@"H2VideoWorker: %@", error ?: @"encoder failed");
            return 1;
        }
        return 0;
    }
}
