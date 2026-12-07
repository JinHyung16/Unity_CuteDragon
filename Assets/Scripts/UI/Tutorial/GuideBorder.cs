using Game.Core;
using Game.DataLoader;
using Game.Utility;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class GuideBorder : MonoBehaviour
    {
        [SerializeField] private RectTransform _root;
        [SerializeField] private Image _top;
        [SerializeField] private Image _bottom;
        [SerializeField] private Image _left;
        [SerializeField] private Image _right;

        private TweenHandle _motion;

        public float Scale { get; private set; } = 1f;

        public void Begin()
        {
            var style = GameRoot.Instance.UITweenStyleDataContainer.Data;
            var color = ColorHelper.Get(ColorType.GuideBorder);
            _top.color = color;
            _bottom.color = color;
            _left.color = color;
            _right.color = color;
            _top.rectTransform.sizeDelta = new Vector2(0f, style.GuideBorderThickness);
            _bottom.rectTransform.sizeDelta = new Vector2(0f, style.GuideBorderThickness);
            _left.rectTransform.sizeDelta = new Vector2(style.GuideBorderThickness, 0f);
            _right.rectTransform.sizeDelta = new Vector2(style.GuideBorderThickness, 0f);
            Apply(style.GuideBorderStartScale);
            gameObject.SetActive(true);
            _motion?.Kill();
            _motion = Tween.Loop(elapsed =>
            {
                var cycle = style.GuideBorderShrinkSeconds + style.GuideBorderPulseSeconds;
                var time = elapsed % cycle;
                var scale = 1f;
                if (time < style.GuideBorderShrinkSeconds)
                {
                    scale = Mathf.LerpUnclamped(style.GuideBorderStartScale, 1f, Tween.Ease(time / style.GuideBorderShrinkSeconds, EaseType.OutQuad));
                }
                else
                {
                    var beat = (time - style.GuideBorderShrinkSeconds) / style.GuideBorderPulseSeconds;
                    scale = 1f + (style.GuideBorderPulseScale - 1f) * Mathf.Sin(beat * Mathf.PI);
                }
                Apply(scale);
            }).SetLink(this);
        }

        private void Apply(float scale)
        {
            Scale = scale;
            _root.localScale = new Vector3(scale, scale, 1f);
        }

        public void End()
        {
            _motion?.Kill();
            _motion = null;
            gameObject.SetActive(false);
        }

        public void Frame(Vector3 worldCenter, Vector2 size)
        {
            var style = GameRoot.Instance.UITweenStyleDataContainer.Data;
            var thickness = style.GuideBorderThickness;
            var pulse = style.GuideBorderPulseScale;
            if (_root.parent is RectTransform parent)
            {
                var rect = parent.rect;
                size = Vector2.Min(size, (rect.size - Vector2.one * thickness * 2f) / pulse);
                var local = parent.InverseTransformPoint(worldCenter);
                var half = size * pulse * 0.5f + Vector2.one * thickness;
                local.x = Mathf.Clamp(local.x, rect.xMin + half.x, rect.xMax - half.x);
                local.y = Mathf.Clamp(local.y, rect.yMin + half.y, rect.yMax - half.y);
                worldCenter = parent.TransformPoint(local);
            }
            _root.position = worldCenter;
            _root.sizeDelta = size;
        }
    }
}
