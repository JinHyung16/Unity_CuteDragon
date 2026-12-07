using Game.DataLoader;
using System;
using Game.Core;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class CombatBannerWindow : BaseWindow, INonBlockingWindow
    {
        public static readonly WindowKey<CombatBannerWindow> Key =
            new WindowKey<CombatBannerWindow>("UI/Windows/CombatBannerWindow");

        [SerializeField] private CanvasGroup _group;

        [SerializeField] private TextMeshProUGUI _title;

        [SerializeField] private UIColorList _bandColors;

        private TweenHandle _tween;

        protected override void Awake()
        {
            base.Awake();
            _group.alpha = 0f;
        }

        protected override void OnClose()
        {
            Kill();
            _group.alpha = 0f;
            base.OnClose();
        }

        public void Play(string text, Color color, float seconds, bool alert)
        {
            _title.text = text;
            _title.color = color;
            _bandColors.Set(alert ? "Alert" : "Normal");

            if (IsOpen() == false)
            {
                OpenInternal(null, () => Restart(seconds));
                return;
            }
            Restart(seconds);
        }

        public bool Showing => _group.alpha > 0.01f;

        private void Restart(float hold)
        {
            var uiTweenStyleData = GameRoot.Instance.UITweenStyleDataContainer.Data;
            if (isActiveAndEnabled == false)
            {
                return;
            }
            Kill();
            Fade(_group.alpha, 1f, () =>
            {
                _tween = null;
                if (hold <= 0f)
                {
                    return;
                }
                _tween = Tween.Delay(Mathf.Max(0f, hold - uiTweenStyleData.CombatBannerFadeSeconds),
                    () => Fade(1f, 0f, () => _tween = null)).SetLink(this);
            });
        }

        private void Fade(float from, float to, Action done)
        {
            var uiTweenStyleData = GameRoot.Instance.UITweenStyleDataContainer.Data;
            _tween = Tween.Value(from, to, uiTweenStyleData.CombatBannerFadeSeconds, alpha => _group.alpha = alpha)
                .SetLink(this)
                .SetOnComplete(() =>
                {
                    _group.alpha = to;
                    done.Invoke();
                });
        }

        private void Kill()
        {
            _tween?.Kill();
            _tween = null;
        }
    }
}
