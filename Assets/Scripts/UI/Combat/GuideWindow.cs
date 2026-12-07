using Game.Core;
using Game.DataLoader;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class GuideWindow : BaseWindow, INonBlockingWindow
    {
        public static readonly WindowKey<GuideWindow> Key = new WindowKey<GuideWindow>("UI/Windows/GuideWindow");

        [SerializeField] private TextMeshProUGUI _label;

        [SerializeField] private RectTransform _finger;

        [SerializeField] private Image _fingerImage;

        [SerializeField] private GuideSwipeTrail _trail;

        private TweenHandle _swipe;
        private Vector2 _origin;
        private int _beat = -1;

        public void Open(string text)
        {
            _label.gameObject.SetActive(text != null);
            if (text != null)
            {
                _label.SetText(text);
            }
            OpenInternal(null, StartSwipe);
        }

        public void Around(Vector2 screenPoint)
        {
            var space = (RectTransform)transform;
            var canvas = space.GetComponentInParent<Canvas>(true).rootCanvas;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(space, screenPoint, camera, out _origin);
        }

        protected override void OnClose()
        {
            _swipe?.Kill();
            _swipe = null;
        }

        private void StartSwipe()
        {
            var style = GameRoot.Instance.UITweenStyleDataContainer.Data;
            _fingerImage.sprite = SpriteLoaders.Instance.Get(style.GuideFingerSpritePath);
            _trail.color = ColorHelper.Get(ColorType.GuideSwipeLine);
            _trail.Begin(style.GuideSwipeTrailWidth, style.GuideSwipeTrailFadeSeconds);
            _beat = -1;
            _swipe?.Kill();
            _swipe = Tween.Loop(Swipe).SetLink(this);
        }

        private void Swipe(float elapsed)
        {
            var style = GameRoot.Instance.UITweenStyleDataContainer.Data;
            var reach = ((RectTransform)transform).rect.width * style.GuideSwipeReachRatio;
            var leg = style.GuideSwipeLoopSeconds * 0.2f;
            float x;
            if (elapsed < leg)
            {
                x = reach * Tween.Ease(elapsed / leg, EaseType.InOutQuad);
            }
            else
            {
                var rest = elapsed - leg;
                var span = leg * 2f;
                var index = (int)(rest / span);
                var u = Tween.Ease((rest - index * span) / span, EaseType.InOutQuad);
                var from = index % 2 == 0 ? reach : -reach;
                x = from - 2f * from * u;
            }
            var at = _origin + new Vector2(x, 0f);
            _finger.anchoredPosition = at;
            _trail.Add(at, _beat < 0);
            _beat = 0;
            _trail.Tick();
        }
    }
}
