using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using Game.System;
using Game.UIFramework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Game.Utility;

namespace Game.UI
{
    public class ElpisGachaWindow : BaseWindow, ILanguageRefresh
    {
        public static readonly WindowKey<ElpisGachaWindow> Key = new WindowKey<ElpisGachaWindow>("UI/Windows/ElpisGachaWindow");

        public interface IListener
        {
            void OnClickRates();
            void OnChangePick(int id);
            void OnClickPull(int count);
        }

        [SerializeField] private Image _pickArt;
        [SerializeField] private TextMeshProUGUI _pickName;
        [SerializeField] private TextMeshProUGUI _pickRole;
        [SerializeField] private TextMeshProUGUI _pity;
        [SerializeField] private RedDotComponent _freeRedDot;
        [SerializeField] private GameObject _pull1CostIcon;

        [SerializeField] private RectTransform _pickRoot;
        
        [SerializeField] private CButton _pull1Button;
        [SerializeField] private TextMeshProUGUI _pull1Label;
        [SerializeField] private TextMeshProUGUI _pull1Cost;

        [SerializeField] private CButton _pull10Button;
        [SerializeField] private TextMeshProUGUI _pull10Label;
        [SerializeField] private TextMeshProUGUI _pull10Cost;

        [SerializeField] private CButton _ratesButton;

        private List<ElpisPickChipComponent> _pickChipList = new List<ElpisPickChipComponent>();
        private IListener _listener;
        private bool _pulled;

        public RectTransform PullOneRect => (RectTransform)_pull1Button.transform;

        protected override void Awake()
        {
            base.Awake();

            _pull1Button.onClick.AddListener(HandlePull1Clicked);
            _pull10Button.onClick.AddListener(HandlePull10Clicked);
            _ratesButton.onClick.AddListener(HandleRatesClicked);
        }

        protected override void OnClose()
        {
            ClearPicks();
            _listener = null;
            _pulled = false;
            base.OnClose();
        }

        public void Open(IListener listener)
        {
            _listener = listener;
            OpenInternal(null, Refresh);
        }

        void ILanguageRefresh.RefreshLanguage()
        {
            Refresh();
        }

        public void Refresh()
        {
            var cost1 = ElpisHelper.GetPullCost(1);
            var cost10 = ElpisHelper.GetPullCost(10);
            var diamond = CurrencyHelper.GetAmount(CurrencyType.Diamond);
            var free = ElpisHelper.UsesFreeRecruit(1);
            ApplyCosts(cost1, cost10, free || diamond >= cost1, diamond >= cost10);
            _freeRedDot.SetVisible(free);
            _pull1CostIcon.SetActive(free == false);
            var firstRecruit = GameManager.Instance.SaveMgr.Data.ElpisRecruitPulls == 0
                && GameRoot.Instance.ElpisRecruitConfigDataContainer.Data.FirstRecruitNewElpis;
            _pity.SetText(firstRecruit
                ? Localization.GetString(LocalKey.Recruit_FirstPickupLocked)
                : Localization.GetString(LocalKey.Shop_Pity, ShopGacha.PityLeft(ShopGachaType.Elpis), Localization.GetString(LocalKey.Shop_PityElpis)));
            if (free)
            {
                _pull1Cost.text = Localization.GetString(LocalKey.Elpis_FreeRecruit, ElpisHelper.GetFreeRecruits());
            }

            var roster = ElpisHelper.GetElpisDataList();
            if (roster == null)
            {
                return;
            }
            var pickId = ElpisHelper.GetPickId();
            ApplyPickList(roster, pickId);
            ApplyPickShowcase(ElpisHelper.Get(pickId));
        }

        private void ApplyPickShowcase(ElpisData elpis)
        {
            _pickName.text = elpis.Name;
            _pickArt.sprite = ElpisHelper.IllustrationOf(elpis.Id);
            _pickRole.text = Localization.GetString(LocalKey.Elpis_Ultimate) + "  " + elpis.UltimateName;
        }

        private void ApplyCosts(int cost1, int cost10, bool canPull1, bool canPull10)
        {
            _pull1Cost.text = Format.Compact(cost1);
            _pull10Cost.text = Format.Compact(cost10);
            _pull1Button.SetLooksDisabled(canPull1 == false);
            _pull10Button.SetLooksDisabled(canPull10 == false);
            ApplyPullLabel(_pull1Label, 1, canPull1);
            ApplyPullLabel(_pull10Label, 10, canPull10);
        }

        private void ApplyPullLabel(TextMeshProUGUI label, int count, bool canPull)
        {
            if (label == null)
            {
                return;
            }

            if (_pulled == false || canPull == false)
            {
                label.text = Localization.GetString(LocalKey.Gacha_PullCount, count);
                return;
            }
            label.text = count > 1
                ? Localization.GetString(LocalKey.Gacha_AgainMulti, count)
                : Localization.GetString(LocalKey.Gacha_Again);
        }

        private void ApplyPickList(IReadOnlyList<ElpisData> roster, int currentPick)
        {
            ClearPicks();
            for(int i = 0; i < roster.Count; ++i)
            {
                var elpis = roster[i];
                if (ElpisHelper.IsPickable(elpis) == false)
                {
                    continue;
                }
                var chip = ElpisPickChipComponent.Auto.CreateForUI(_pickRoot);
                if (chip == null)
                {
                    continue;
                }

                chip.SetData(elpis.Id, elpis.Name);
                chip.SetSelected(elpis.Id == currentPick);
                chip.OnClicked += HandlePickClicked;
                _pickChipList.Add(chip);
            }
        }

        private void ClearPicks()
        {
            for(int i = 0; i < _pickChipList.Count; ++i)
            {
                ElpisPickChipComponent.Auto.Release(_pickChipList[i]);
            }
            _pickChipList.Clear();
        }

        private void HandlePull1Clicked()
        {
            _pulled = true;
            _listener?.OnClickPull(1);
        }

        private void HandlePull10Clicked()
        {
            _pulled = true;
            _listener?.OnClickPull(10);
        }

        private void HandleRatesClicked()
        {
            _listener?.OnClickRates();
        }

        private void HandlePickClicked(int id)
        {
            _listener?.OnChangePick(id);
        }
    }
}
