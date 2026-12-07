using Game.Core;
using Game.DataLoader;
using Game.UIFramework;
using Game.Utility;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class PipsComponent : BaseComponent, IPoolable
    {
        public static readonly PrefabAuto<PipsComponent> Auto =
            PrefabAuto.Get<PipsComponent>("UI/Components/PipsComponent");

        [SerializeField] private Image _on;
        [SerializeField] private Image _off;
        [SerializeField] private Image _grown;
        [SerializeField] private UIEnableController _state;
        [SerializeField] private UIColorList _blinkColors;

        private static readonly string[] BlinkKeys = { "Yellow", "White", "Dark" };

        private TweenHandle _blink;

        private TweenHandle _flip;

        void IPoolable.OnSpawn()
        {
        }

        void IPoolable.OnDespawn()
        {
            StopBlink();
            StopFlip();
        }

        public void SetType(PipsType pipsType)
        {
            var data = GameRoot.Instance.PipsDataContainer.GetByType(pipsType);
            _on.sprite = SpriteLoaders.Instance.Get(data.OnPath);
            _off.sprite = SpriteLoaders.Instance.Get(data.OffPath);
            _grown.sprite = SpriteLoaders.Instance.Get(data.GrownPath);
        }

        public void SetData(bool on, Color color)
        {
            StopBlink();
            StopFlip();
            _state.Set(on ? "On" : "Off");
            (on ? _on : _off).color = color;
        }

        public void Flip(float delay, float seconds, Color color)
        {
            StopFlip();
            _state.Set("Off");
            var rect = RectTransform;
            var scale = rect.localScale;
            var swapped = false;
            _flip = Tween.Delay(delay, () =>
            {
                _flip = Tween.Play(seconds, t =>
                {
                    var half = t < 0.5f;
                    if (half == false && swapped == false)
                    {
                        swapped = true;
                        _state.Set("On");
                        _on.color = color;
                    }
                    var x = half ? 1f - t * 2f : t * 2f - 1f;
                    rect.localScale = new Vector3(scale.x * x, scale.y, scale.z);
                    if (t >= 1f)
                    {
                        rect.localScale = scale;
                    }
                }).SetLink(this);
            }).SetLink(this);
        }

        private void StopFlip()
        {
            _flip?.Kill();
            _flip = null;
        }

        public void SetBlink(float cycleSeconds)
        {
            StopBlink();
            if (cycleSeconds <= 0f)
            {
                return;
            }
            var step = cycleSeconds / BlinkKeys.Length;
            _blink = Tween.Loop(elapsed => _blinkColors.Set(BlinkKeys[(int)(elapsed % cycleSeconds / step) % BlinkKeys.Length])).SetLink(this);
        }

        private void StopBlink()
        {
            _blink?.Kill();
            _blink = null;
        }

        public void SetGrown()
        {
            StopBlink();
            _state.Set("Grown");
            _on.color = Color.white;
        }
    }
}
