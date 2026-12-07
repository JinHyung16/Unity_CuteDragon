using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using Game.System;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

namespace Game.UI
{
    public class BloodlineWindow : BaseWindow
        , ICurrencyBarOwner
        , ILobbyMenuWindow
        , ILanguageRefresh
        , ElementEnhancePanel.IListener
    {
        public static readonly WindowKey<BloodlineWindow> Key = new WindowKey<BloodlineWindow>("UI/Windows/BloodlineWindow");

        public interface IListener
        {
            void OnClickAwaken(BloodlineAwakenType awakenType);
            void OnClickCard(int index, Vector2 screenPoint);
            void OnClickRates(Vector2 screenPoint);
            void OnClickTotal(Vector2 screenPoint);
            void OnClickLocked(SystemUnlockType unlockType);
            void OnClickElementStar(ElementType elementType);
            void OnShowSkillPanel(SkillCardPanel panel);
            void OnHideSkillPanel(SkillCardPanel panel);
        }

        public const int TraitTab = 0;
        public const int SkillTab = 1;
        public const int ElementTab = 2;

        [SerializeField] private List<CurrencyType> _currencyTypeList = new List<CurrencyType>();
        [SerializeField] private TabBar _tabBar;
        [FormerlySerializedAs("_upgradeRoot")]
        [SerializeField] private GameObject _traitRoot;
        [SerializeField] private SkillCardPanel _skillPanel;
        [SerializeField] private ElementEnhancePanel _elementPanel;
        [SerializeField] private GameObject _skillTabLock;
        [SerializeField] private GameObject _elementTabLock;
        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private TextMeshProUGUI _attack;
        [SerializeField] private CButton _totalButton;
        [SerializeField] private CButton _rateButton;
        [SerializeField] private RectTransform _cardRoot;
        [FormerlySerializedAs("_upgradeButton")]
        [SerializeField] private CButton _normalButton;
        [SerializeField] private RedDotComponent _normalRedDot;
        [FormerlySerializedAs("_cost")]
        [SerializeField] private TextMeshProUGUI _normalCost;
        [SerializeField] private TextMeshProUGUI _stoneLeft;
        [SerializeField] private CButton _specialButton;
        [SerializeField] private RedDotComponent _specialRedDot;
        [FormerlySerializedAs("_specialStone")]
        [SerializeField] private TextMeshProUGUI _specialCost;
        [SerializeField] private TextMeshProUGUI _legendaryLeft;
        [SerializeField] private CanvasGroup _tierUpGroup;
        [SerializeField] private TextMeshProUGUI _tierUpText;
        [SerializeField] private RectTransform _stoneFly;

        private readonly List<TraitCardEntry> _entryList = new List<TraitCardEntry>(16);
        private readonly List<TraitCardComponent> _cardList = new List<TraitCardComponent>(16);
        private readonly List<TweenHandle> _tweenList = new List<TweenHandle>(4);
        private int _shownTab;
        private IListener _listener;

        LobbyMenuType ILobbyMenuWindow.MenuType => LobbyMenuType.Research;

        IReadOnlyList<CurrencyType> ICurrencyBarOwner.CurrencyTypeList => _currencyTypeList;

        public RectTransform UpgradeRect => (RectTransform)_normalButton.transform;

        public SkillCardPanel SkillPanel => _skillPanel;

        public RectTransform SkillTabRect => _tabBar.TabRect(SkillTab);

        public RectTransform TraitTabRect => _tabBar.TabRect(TraitTab);

        public bool SkillShown => _shownTab == SkillTab;

        public bool TraitShown => _shownTab == TraitTab;

        public RectTransform ElementTabRect => _tabBar.TabRect(ElementTab);

        public bool ElementShown => _shownTab == ElementTab;

        public RectTransform ElementStarRect => _elementPanel.StarRect(ElementHelper.ElpisElement(ElpisHelper.GetEquippedId()));

        protected override void Awake()
        {
            base.Awake();
            _normalButton.onClick.AddListener(() => _listener?.OnClickAwaken(BloodlineAwakenType.Normal));
            _specialButton.onClick.AddListener(() => _listener?.OnClickAwaken(BloodlineAwakenType.Special));
            _totalButton.onClick.AddListener(() => _listener?.OnClickTotal(TooltipPopup.ScreenPointOf((RectTransform)_totalButton.transform)));
            _rateButton.onClick.AddListener(() => _listener?.OnClickRates(TooltipPopup.ScreenPointOf((RectTransform)_rateButton.transform)));
            _tabBar.OnTabSelected += HandleTabSelected;
        }

        public void Open(IListener listener, int tab)
        {
            _listener = listener;
            OpenInternal(null, Refresh);
            SelectTab(tab);
        }

        public void SelectTab(int tab)
        {
            ShowTab(IsTabLocked(tab) ? TraitTab : tab);
        }

        protected override void OnClose()
        {
            KillTweens();
            HideSkillPanel();
            _elementPanel.Close();
            ReleaseCards();
            _listener = null;
            base.OnClose();
        }

        void ILanguageRefresh.RefreshLanguage()
        {
            Refresh();
        }

        public void Refresh()
        {
            BloodlineHelper.BuildCards(_entryList);
            while (_cardList.Count < _entryList.Count)
            {
                var card = TraitCardComponent.Auto.CreateForUI(_cardRoot);
                card.OnClicked += HandleCardClicked;
                _cardList.Add(card);
            }
            while (_cardList.Count > _entryList.Count)
            {
                TraitCardComponent.Auto.Release(_cardList[_cardList.Count - 1]);
                _cardList.RemoveAt(_cardList.Count - 1);
            }
            for(int i = 0; i < _entryList.Count; ++i)
            {
                _cardList[i].SetData(_entryList[i]);
            }
            _title.SetText(BloodlineHelper.CurrentTitle());
            _attack.SetText(Format.Damage(BloodlineHelper.Attack()));
            _normalCost.SetText(BloodlineHelper.Level() == 0 ? BloodlineHelper.NormalCost() + " " + Localization.GetString(LocalKey.Bloodline_FirstAwakenTag) : BloodlineHelper.NormalCost());
            _specialCost.SetText(BloodlineHelper.SpecialCost());
            _normalButton.SetLooksDisabled(BloodlineHelper.LacksNormalCost());
            _specialButton.SetLooksDisabled(BloodlineHelper.LacksSpecialCost());
            _normalRedDot.SetVisible(NoticeHelper.Trait() && BloodlineHelper.LacksNormalCost() == false);
            _specialRedDot.SetVisible(NoticeHelper.Trait() && BloodlineHelper.LacksSpecialCost() == false);
            _stoneLeft.SetText(BloodlineHelper.StoneLeftText());
            _legendaryLeft.SetText(BloodlineHelper.LegendaryLeftText());
            RefreshTabs();
        }

        public void PlayAwaken(BloodlineAwakenResult result)
        {
            var bloodlineStyleData = GameRoot.Instance.BloodlineStyleDataContainer.Data;
            var index = BloodlineHelper.IndexOf(result.Card);
            if (index >= 0 && index < _cardList.Count)
            {
                var effect = BloodlineHelper.EffectLine(result.Card);
                _cardList[index].PlayAwaken(effect, result.Card.Grade >= SkillGradeType.Epic, bloodlineStyleData.CardFlipSeconds, bloodlineStyleData.CardGlowSeconds, bloodlineStyleData.LevelPopSeconds,
                    bloodlineStyleData.EffectLineHoldSeconds, bloodlineStyleData.FadeSeconds);
            }
            if (result.StoneGained)
            {
                PlayStoneFly();
            }
            if (result.TierUp)
            {
                PlayTierUp(BloodlineHelper.Tier());
            }
        }

        public void RefreshElement()
        {
            if (_elementPanel.gameObject.activeSelf)
            {
                _elementPanel.RefreshElement();
            }
            RefreshTabs();
        }

        void ElementEnhancePanel.IListener.OnClickStar(ElementType elementType)
        {
            _listener?.OnClickElementStar(elementType);
        }

        private void HandleCardClicked(int index, RectTransform rect)
        {
            _listener?.OnClickCard(index, TooltipPopup.ScreenPointOf(rect));
        }

        private void RefreshTabs()
        {
            _skillTabLock.SetActive(SystemUnlockHelper.IsLockShown(SystemUnlockType.Skill));
            _elementTabLock.SetActive(SystemUnlockHelper.IsLockShown(SystemUnlockType.ElementEnhance));
            _tabBar.SetNotice(TraitTab, NoticeHelper.Trait());
            _tabBar.SetNotice(SkillTab, NoticeHelper.SkillCard());
            _tabBar.SetNotice(ElementTab, NoticeHelper.ElementEnhance());
        }

        private static SystemUnlockType UnlockOf(int tab)
        {
            switch (tab)
            {
                case SkillTab:
                    return SystemUnlockType.Skill;
                case ElementTab:
                    return SystemUnlockType.ElementEnhance;
                default:
                    return SystemUnlockType.Research;
            }
        }

        private static bool IsTabLocked(int tab)
        {
            return tab != TraitTab && SystemUnlockHelper.IsUnlocked(UnlockOf(tab)) == false;
        }

        private void HandleTabSelected(int index)
        {
            if (IsTabLocked(index))
            {
                _tabBar.Select(_shownTab, false);
                _listener?.OnClickLocked(UnlockOf(index));
                return;
            }
            ShowTab(index);
        }

        private void ShowTab(int index)
        {
            _shownTab = index;
            _tabBar.Select(index, false);
            _traitRoot.SetActive(index == TraitTab);
            if (index == SkillTab)
            {
                if (_skillPanel.IsShown == false)
                {
                    _listener?.OnShowSkillPanel(_skillPanel);
                }
            }
            else
            {
                HideSkillPanel();
            }
            if (index == ElementTab)
            {
                var element = ElementHelper.ElpisElement(ElpisHelper.GetEquippedId());
                _elementPanel.Open(this, ElementEnhanceHelper.TabOf(element));
                return;
            }
            _elementPanel.Close();
        }

        private void HideSkillPanel()
        {
            if (_skillPanel.IsShown)
            {
                _listener?.OnHideSkillPanel(_skillPanel);
            }
        }

        private void PlayStoneFly()
        {
            var bloodlineStyleData = GameRoot.Instance.BloodlineStyleDataContainer.Data;
            _stoneFly.position = _normalButton.transform.position;
            _stoneFly.gameObject.SetActive(true);
            var delta = (Vector2)(_stoneFly.parent.InverseTransformPoint(_specialButton.transform.position) - _stoneFly.localPosition);
            var seconds = bloodlineStyleData.DragonBloodStoneFlySeconds;
            _tweenList.Add(Tween.Move(_stoneFly, _stoneFly.anchoredPosition + delta, seconds));
            _tweenList.Add(Tween.Delay(seconds, () => _stoneFly.gameObject.SetActive(false)));
        }

        private void PlayTierUp(int tier)
        {
            var bloodlineStyleData = GameRoot.Instance.BloodlineStyleDataContainer.Data;
            _tierUpText.SetText(BloodlineHelper.TierUpText(tier));
            _tierUpGroup.alpha = 0f;
            _tierUpGroup.gameObject.SetActive(true);
            _tweenList.Add(Tween.Fade(_tierUpGroup, 1f, bloodlineStyleData.TitleBandShowSeconds));
            _tweenList.Add(Tween.Delay(bloodlineStyleData.TitleBandShowSeconds + bloodlineStyleData.TitleBandHoldSeconds,
                () => _tweenList.Add(Tween.Fade(_tierUpGroup, 0f, bloodlineStyleData.FadeSeconds))));
        }

        private void ReleaseCards()
        {
            for(int i = 0; i < _cardList.Count; ++i)
            {
                TraitCardComponent.Auto.Release(_cardList[i]);
            }
            _cardList.Clear();
        }

        private void KillTweens()
        {
            for(int i = 0; i < _tweenList.Count; ++i)
            {
                _tweenList[i]?.Kill();
            }
            _tweenList.Clear();
            _tierUpGroup.alpha = 0f;
            _stoneFly.gameObject.SetActive(false);
        }
    }
}
