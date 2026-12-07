using Game.Core;
using Game.DataLoader;
using System.Collections.Generic;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    public class CombatPowerToast : BaseWindow, INonBlockingWindow
    {
        public static readonly WindowKey<CombatPowerToast> Key = new WindowKey<CombatPowerToast>("UI/Popup/CombatPowerToast");

        [SerializeField] private CanvasGroup _group;
        [SerializeField] private TextMeshProUGUI _value;
        [SerializeField] private TextMeshProUGUI _delta;

        private readonly List<TweenHandle> _tweenList = new List<TweenHandle>(4);

        public void Show(double from, double to)
        {
            var uiTweenStyleData = GameRoot.Instance.UITweenStyleDataContainer.Data;
            Kill();
            _delta.SetText(CombatPowerHelper.Text(to - from));
            _value.SetText(CombatPowerHelper.Text(from));
            if (IsOpen() == false)
            {
                OpenInternal();
            }
            _group.alpha = 0f;
            _tweenList.Add(Tween.Fade(_group, 1f, uiTweenStyleData.CombatPowerToastFadeInSeconds));
            _tweenList.Add(Tween.Value(0f, 1f, uiTweenStyleData.CombatPowerToastCountSeconds,
                t => _value.SetText(CombatPowerHelper.Text(global::System.Math.Round(from + (to - from) * t)))).SetEase(EaseType.OutCubic));
            _tweenList.Add(Tween.Delay(uiTweenStyleData.CombatPowerToastCountSeconds + uiTweenStyleData.CombatPowerToastHoldSeconds,
                () => _tweenList.Add(Tween.Fade(_group, 0f, uiTweenStyleData.CombatPowerToastFadeOutSeconds).SetOnComplete(ForcedClose))));
        }

        protected override void OnClose()
        {
            Kill();
            base.OnClose();
        }

        private void Kill()
        {
            for(int i = 0; i < _tweenList.Count; ++i)
            {
                _tweenList[i]?.Kill();
            }
            _tweenList.Clear();
        }
    }
}
