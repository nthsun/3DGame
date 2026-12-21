#import <AVFoundation/AVFoundation.h>
#import <CoreVideo/CoreVideo.h>
#import <ImageIO/ImageIO.h>
#import <Vision/Vision.h>
#include <stdint.h>
#include <string.h>

#define SA_EXPORT __attribute__((visibility("default")))

SA_EXPORT int SAHandPermission(void)
{
    return (int)[AVCaptureDevice authorizationStatusForMediaType:AVMediaTypeVideo];
}

SA_EXPORT void SAHandRequestPermission(void)
{
    [AVCaptureDevice requestAccessForMediaType:AVMediaTypeVideo completionHandler:^(__unused BOOL granted) {}];
}

SA_EXPORT int SAHandTrack(const uint8_t *rgba, int width, int height, int clockwise, int mirrored,
                         float *results, int capacity)
{
    if (!rgba || !results || width <= 0 || height <= 0 || capacity < 128) return -1;
    if (@available(macOS 12.0, *)) {
        @autoreleasepool {
            CVPixelBufferRef image = NULL;
            if (CVPixelBufferCreate(kCFAllocatorDefault, width, height, kCVPixelFormatType_32BGRA, NULL, &image) != kCVReturnSuccess)
                return -2;

            if (CVPixelBufferLockBaseAddress(image, 0) != kCVReturnSuccess) {
                CVPixelBufferRelease(image);
                return -2;
            }
            uint8_t *pixels = CVPixelBufferGetBaseAddress(image);
            size_t stride = CVPixelBufferGetBytesPerRow(image);
            for (int y = 0; y < height; y++) {
                const uint8_t *source = rgba + (size_t)(mirrored ? y : height - 1 - y) * width * 4;
                uint8_t *row = pixels + (size_t)y * stride;
                for (int x = 0; x < width; x++, source += 4, row += 4) {
                    row[0] = source[2];
                    row[1] = source[1];
                    row[2] = source[0];
                    row[3] = 255;
                }
            }
            CVPixelBufferUnlockBaseAddress(image, 0);
            CGImagePropertyOrientation rotation = kCGImagePropertyOrientationUp;
            switch (clockwise) {
                case 90: rotation = kCGImagePropertyOrientationRight; break;
                case 180: rotation = kCGImagePropertyOrientationDown; break;
                case 270: rotation = kCGImagePropertyOrientationLeft; break;
            }
            VNDetectHumanHandPoseRequest *request = [[VNDetectHumanHandPoseRequest alloc] init];
            request.maximumHandCount = 2;
            VNImageRequestHandler *handler = [[VNImageRequestHandler alloc] initWithCVPixelBuffer:image
                                                                                    orientation:rotation
                                                                                        options:@{}];
            BOOL ok = [handler performRequests:@[request] error:NULL];
            CVPixelBufferRelease(image);
            if (!ok) return -3;

            NSArray *joints = @[
                VNHumanHandPoseObservationJointNameWrist,
                VNHumanHandPoseObservationJointNameThumbCMC, VNHumanHandPoseObservationJointNameThumbMP,
                VNHumanHandPoseObservationJointNameThumbIP, VNHumanHandPoseObservationJointNameThumbTip,
                VNHumanHandPoseObservationJointNameIndexMCP, VNHumanHandPoseObservationJointNameIndexPIP,
                VNHumanHandPoseObservationJointNameIndexDIP, VNHumanHandPoseObservationJointNameIndexTip,
                VNHumanHandPoseObservationJointNameMiddleMCP, VNHumanHandPoseObservationJointNameMiddlePIP,
                VNHumanHandPoseObservationJointNameMiddleDIP, VNHumanHandPoseObservationJointNameMiddleTip,
                VNHumanHandPoseObservationJointNameRingMCP, VNHumanHandPoseObservationJointNameRingPIP,
                VNHumanHandPoseObservationJointNameRingDIP, VNHumanHandPoseObservationJointNameRingTip,
                VNHumanHandPoseObservationJointNameLittleMCP, VNHumanHandPoseObservationJointNameLittlePIP,
                VNHumanHandPoseObservationJointNameLittleDIP, VNHumanHandPoseObservationJointNameLittleTip
            ];
            int count = (int)MIN(request.results.count, 2);
            memset(results, 0, 128 * sizeof(float));
            for (int hand = 0; hand < count; hand++) {
                VNHumanHandPoseObservation *observation = request.results[hand];
                float *output = results + hand * 64;
                output[0] = (float)observation.chirality;
                NSDictionary *points = [observation recognizedPointsForJointsGroupName:VNHumanHandPoseObservationJointsGroupNameAll error:NULL];
                for (int joint = 0; joint < 21; joint++) {
                    VNRecognizedPoint *point = points[joints[joint]];
                    if (!point) continue;
                    output[1 + joint * 3] = (float)point.location.x;
                    output[2 + joint * 3] = (float)point.location.y;
                    output[3 + joint * 3] = point.confidence;
                }
            }
            return count;
        }
    }
    return -4;
}
