using System;
using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using Game.UIFramework;
using TMPro;
using UnityEngine;
using Game.Utility;

namespace Game.UI
{
    public class RewardTierPopup : BaseWindow
    {
        public static readonly WindowKey<RewardTierPopup> Key = new WindowKey<RewardTierPopup>("UI/Popup/RewardTierPopup");

        [SerializeField] private CButton _closeButton;

        [SerializeField] private RectTransform _tierRoot;

        [SerializeField] private TextMeshProUGUI _goldValue;

        private readonly List<ScoreTierComponent> _tierItemList = new List<ScoreTierComponent>(4);

        private readonly List<PurifyScoreTierData> _tierList = new List<PurifyScoreTierData>(4);

        protected override void Awake()
        {
            base.Awake();
            _closeButton.onClick.AddListener(Close);
        }

        public void Open()
        {
            OpenInternal(null, Refresh);
        }

        protected override void OnClose()
        {
            ReleaseTiers();
            base.OnClose();
        }

        private void Refresh()
        {
            ReleaseTiers();
            var result = CombatHelper.GetLastResult();
            if (result == null)
            {
                _goldValue.SetText(string.Empty);
                return;
            }

            _tierList.Clear();
            _tierList.AddRange(GameRoot.Instance.PurifyScoreTierDataContainer.AllValueList);
            _tierList.Sort((a, b) => b.MinRate.CompareTo(a.MinRate));
            var invariant = global::System.Globalization.CultureInfo.InvariantCulture;
            for(int i = 0; i < _tierList.Count; ++i)
            {
                var tier = _tierList[i];
                var item = ScoreTierComponent.Auto.CreateForUI(_tierRoot);
                var score = (int)Math.Ceiling(tier.MinRate * result.PurifyScoreFull);
                var reached = Math.Abs(tier.RewardMultiplier - result.RewardMultiplier) < 0.0001f;
                item.SetData(
                    Localization.GetString(LocalKey.Result_TierMultiplier, tier.RewardMultiplier.ToString("0.#", invariant)),
                    Localization.GetString(LocalKey.Result_TierScore, Format.Compact(score)),
                    ColorHelper.Get(reached ? ColorType.FleetGold : ColorType.PublicDisabledText));
                _tierItemList.Add(item);
            }

            _goldValue.SetText(Localization.GetString(LocalKey.Result_TierGold,
                Format.Compact(result.GoldRun + result.ClearBonus), Format.Compact(result.Earned)));
        }

        private void ReleaseTiers()
        {
            for(int i = 0; i < _tierItemList.Count; ++i)
            {
                _tierItemList[i].Release();
            }
            _tierItemList.Clear();
        }
    }
}
