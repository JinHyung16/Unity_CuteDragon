using Game.DataLoader;
using Game.Core;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    public class CombatPowerComponent : BaseComponent, IUpdate
    {
        [SerializeField] private TextMeshProUGUI _value;
        [SerializeField] private TextMeshProUGUI _delta;
        [SerializeField] private CanvasGroup _deltaGroup;
        [SerializeField] private UIColorList _deltaColors;

        private double _shown = -1d;

        private bool _dirty;

        public void Open()
        {
            GameEvents.OnStatsInvalidated += MarkDirty;
            _deltaGroup.alpha = 0f;
            _shown = -1d;
            Show();
        }

        public void Close()
        {
            GameEvents.OnStatsInvalidated -= MarkDirty;
            Tween.Kill(this);
        }

        private void MarkDirty()
        {
            _dirty = true;
        }

        void IUpdate.OnUpdate(float deltaTime)
        {
            if (_dirty == false)
            {
                return;
            }
            _dirty = false;
            Show();
        }

        private void Show()
        {
            var uiTweenStyleData = GameRoot.Instance.UITweenStyleDataContainer.Data;
            var power = Mathf.Round((float)CombatPowerHelper.Current());
            if (_shown >= 0d && power != _shown)
            {
                var diff = power - _shown;
                _delta.SetText((diff > 0d ? "↑" : "↓") + CombatPowerHelper.Text(global::System.Math.Abs(diff)));
                _deltaColors.Set(diff > 0d ? "Up" : "Down");
                Tween.Kill(this);
                _deltaGroup.alpha = 1f;
                Tween.Fade(_deltaGroup, 0f, uiTweenStyleData.CombatPowerDeltaSeconds).SetLink(this);
            }
            _shown = power;
            _value.SetText(CombatPowerHelper.Text(power));
        }
    }
}
