#import <Foundation/Foundation.h>

NS_ASSUME_NONNULL_BEGIN

/// Binary frame written atomically by H2VideoWorker.
/// Layout: header followed by avcC (key frames only), then AVCC access-unit bytes.
typedef struct __attribute__((packed)) {
    uint32_t magic;          // 'H2V1'
    uint16_t version;
    uint16_t flags;          // bit 0: key frame
    uint32_t width;
    uint32_t height;
    uint64_t sequence;
    uint64_t timestampUS;
    uint32_t configurationLength;
    uint32_t payloadLength;
} H2VideoFrameHeader;

static const uint32_t H2VideoFrameMagic = 0x31563248;
static const uint16_t H2VideoFrameKey = 1u;

NS_ASSUME_NONNULL_END
