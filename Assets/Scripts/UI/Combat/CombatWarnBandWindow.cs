using Game.Core;
using Game.DataLoader;
using Game.UIFramework;
using Game.Utility;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class CombatWarnBandWindow : BaseWindow, INonBlockingWindow
    {
        public static readonly WindowKey<CombatWarnBandWindow> Key =
            new WindowKey<CombatWarnBandWindow>("UI/Popup/CombatWarnBandWindow");

        [SerializeField] private RectTransform _leftMark;

        [SerializeField] private CanvasGroup _leftGroup;

        [SerializeField] private RectTransform _rightMark;

        [SerializeField] private CanvasGroup _rightGroup;

        [SerializeField] private RectTransform _leftStripe;

        [SerializeField] private RectTransform _rightStripe;

        [SerializeField] private Image _stripeImage;

        private Vector2 _leftHome;

        private Vector2 _rightHome;

        private Vector2 _leftStripeHome;

        private Vector2 _rightStripeHome;

        private float _tile;

        private float _seconds;

        private TweenHandle _timeline;

        protected override void Awake()
        {
            base.Awake();
            _leftHome = _leftMark.anchoredPosition;
            _rightHome = _rightMark.anchoredPosition;
            _tile = _stripeImage.sprite.rect.height / _stripeImage.pixelsPerUnit;
            _leftStripe.sizeDelta = new Vector2(_leftStripe.sizeDelta.x, _tile);
            _rightStripe.sizeDelta = new Vector2(_rightStripe.sizeDelta.x, _tile);
            _leftStripeHome = _leftStripe.anchoredPosition;
            _rightStripeHome = _rightStripe.anchoredPosition;
            Apply(0f);
        }

        protected override void OnClose()
        {
            KillTween();
            Apply(0f);
            base.OnClose();
        }

        public void Play(float seconds)
        {
            if (IsOpen() == false)
            {
                OpenInternal(null, () => Restart(seconds));
                return;
            }
            Restart(seconds);
        }

        private void Restart(float seconds)
        {
            KillTween();
            _seconds = seconds;
            Apply(0f);
            _timeline = Tween.Play(seconds, Apply)
                .SetLink(this)
                .SetOnComplete(() =>
                {
                    _timeline = null;
                    ForcedClose();
                });
        }

        private void Apply(float t)
        {
            var away = Mathf.Abs(Slide(t));
            _leftMark.anchoredPosition = _leftHome - new Vector2(away * _leftMark.rect.width, 0f);
            _rightMark.anchoredPosition = _rightHome + new Vector2(away * _rightMark.rect.width, 0f);

            var uiTweenStyleData = GameRoot.Instance.UITweenStyleDataContainer.Data;
            var flow = Mathf.Repeat(t * _seconds * uiTweenStyleData.CombatWarnBandFlowSpeed, _tile);
            _leftStripe.anchoredPosition = _leftStripeHome + new Vector2(0f, _tile * 0.5f - flow);
            _rightStripe.anchoredPosition = _rightStripeHome + new Vector2(0f, flow - _tile * 0.5f);

            var alpha = Alpha(t);
            _leftGroup.alpha = alpha;
            _rightGroup.alpha = alpha;
        }

        private float Slide(float t)
        {
            var uiTweenStyleData = GameRoot.Instance.UITweenStyleDataContainer.Data;
            if (t < uiTweenStyleData.CombatWarnBandSlideInEnd)
            {
                return Mathf.LerpUnclamped(1f, 0f, Ease(t / uiTweenStyleData.CombatWarnBandSlideInEnd));
            }
            if (t < uiTweenStyleData.CombatWarnBandSlideOutStart)
            {
                return 0f;
            }
            return Mathf.LerpUnclamped(0f, -1f,
                Ease((t - uiTweenStyleData.CombatWarnBandSlideOutStart) / (1f - uiTweenStyleData.CombatWarnBandSlideOutStart)));
        }

        private float Alpha(float t)
        {
            var uiTweenStyleData = GameRoot.Instance.UITweenStyleDataContainer.Data;
            if (t < uiTweenStyleData.CombatWarnBandFadeInEnd)
            {
                return Mathf.LerpUnclamped(0f, 1f, Ease(t / uiTweenStyleData.CombatWarnBandFadeInEnd));
            }
            if (t < uiTweenStyleData.CombatWarnBandSlideOutStart)
            {
                return 1f;
            }
            return Mathf.LerpUnclamped(1f, uiTweenStyleData.CombatWarnBandExitAlpha,
                Ease((t - uiTweenStyleData.CombatWarnBandSlideOutStart) / (1f - uiTweenStyleData.CombatWarnBandSlideOutStart)));
        }

        private float Ease(float t)
        {
            var uiTweenStyleData = GameRoot.Instance.UITweenStyleDataContainer.Data;
            return Tween.CubicBezier(uiTweenStyleData.CombatWarnBandEaseX1, uiTweenStyleData.CombatWarnBandEaseY1, uiTweenStyleData.CombatWarnBandEaseX2, uiTweenStyleData.CombatWarnBandEaseY2, t);
        }

        private void KillTween()
        {
            _timeline?.Kill();
            _timeline = null;
        }
    }
}
