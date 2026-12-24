#import <UIKit/UIKit.h>

extern "C" void TrainOutImpact(int style)
{
    if (style < 0 || style > 4) return;
    void (^emit)(void) = ^{
        static UIImpactFeedbackGenerator *generators[5];
        if (!generators[style])
            generators[style] = [[UIImpactFeedbackGenerator alloc] initWithStyle:(UIImpactFeedbackStyle)style];
        [generators[style] impactOccurred];
    };
    if ([NSThread isMainThread]) emit();
    else dispatch_async(dispatch_get_main_queue(), emit);
}
