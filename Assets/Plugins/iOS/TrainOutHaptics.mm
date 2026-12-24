#import <UIKit/UIKit.h>

extern "C" void TrainOutImpact(int strong)
{
    dispatch_async(dispatch_get_main_queue(), ^{
        UIImpactFeedbackStyle style = strong ? UIImpactFeedbackStyleMedium : UIImpactFeedbackStyleLight;
        UIImpactFeedbackGenerator *feedback = [[UIImpactFeedbackGenerator alloc] initWithStyle:style];
        [feedback impactOccurred];
#if !__has_feature(objc_arc)
        [feedback release];
#endif
    });
}
