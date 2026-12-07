using Game.DataLoader;
using System;
using Game.Core;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    public class WaveToastPanel : BasePanel, IUpdate
    {
        [SerializeField] private CanvasGroup _group;

        [SerializeField] private TextMeshProUGUI _text;

        private int _shownWave;

        private TweenHandle _tween;

        public void Open()
        {
            _shownWave = 0;
            Kill();
            _group.alpha = 0f;
            Show();
        }

        public void Close()
        {
            Kill();
            _group.alpha = 0f;
            Hide();
        }

        void IUpdate.OnUpdate(float deltaTime)
        {
            var uiTweenStyleData = GameRoot.Instance.UITweenStyleDataContainer.Data;
            CombatHelper.GetWaveProgress(out var wave, out var total);
            if (wave <= 0 || wave == _shownWave)
            {
                return;
            }
            _shownWave = wave;
            _text.SetText(Localization.GetString(LocalKey.CombatUi_WaveCount, wave, total));
            Kill();
            Fade(_group.alpha, 1f, () =>
                _tween = Tween.Delay(uiTweenStyleData.WaveToastHoldSeconds, () => Fade(1f, 0f, () => _tween = null)).SetLink(this));
        }

        private void Fade(float from, float to, Action done)
        {
            var uiTweenStyleData = GameRoot.Instance.UITweenStyleDataContainer.Data;
            _tween = Tween.Value(from, to, uiTweenStyleData.WaveToastFadeSeconds, alpha => _group.alpha = alpha)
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
