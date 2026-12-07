#import <UIKit/UIKit.h>

// 짧은 햅틱. Game.Utility.Haptics 가 iOS 에서 부른다. intensity 는 설정의 진동 세기 0~1 이다
extern "C" void _HapticLight(float intensity)
{
    UIImpactFeedbackGenerator *generator = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleLight];
    [generator prepare];
    if (@available(iOS 13.0, *))
    {
        [generator impactOccurredWithIntensity:intensity];
    }
    else
    {
        [generator impactOccurred];
    }
}
