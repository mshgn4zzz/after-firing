#import <UIKit/UIKit.h>

static unsigned long generation;

static void AFImpact(CGFloat strength)
{
    if (UIApplication.sharedApplication.applicationState != UIApplicationStateActive) return;
    UIImpactFeedbackGenerator *generator =
        [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleLight];
    [generator impactOccurredWithIntensity:strength];
#if !__has_feature(objc_arc)
    [generator release];
#endif
}

extern "C" void AFGlazeTouch(int cue)
{
    dispatch_async(dispatch_get_main_queue(), ^{
        const unsigned long ticket = ++generation;
        switch (cue) {
            case 1: AFImpact(0.25); break;
            case 2: AFImpact(0.31); break;
            case 3: AFImpact(0.39); break;
            case 4:
            case 6: {
                AFImpact(cue == 4 ? 0.21 : 0.38);
                const int delay = cue == 4 ? 45 : 78;
                dispatch_after(dispatch_time(DISPATCH_TIME_NOW, delay * NSEC_PER_MSEC), dispatch_get_main_queue(), ^{
                    if (ticket == generation) AFImpact(cue == 4 ? 0.39 : 0.62);
                });
                break;
            }
            case 5: AFImpact(0.56); break;
            case 7: AFImpact(0.4); break;
            default: break;
        }
    });
}
