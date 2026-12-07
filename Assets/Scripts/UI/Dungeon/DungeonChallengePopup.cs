using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using Game.System;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class DungeonChallengePopup : BaseWindow, ILanguageRefresh, IWindowUpdate
    {
        public static readonly WindowKey<DungeonChallengePopup> Key = new WindowKey<DungeonChallengePopup>("UI/Popup/DungeonChallengePopup");

        public interface IListener
        {
            void OnClickChallengeEnter(DungeonType dungeonType, ElementType element, EquipmentPartType partA, EquipmentPartType partB);
            void OnClickChallengeSweep(DungeonType dungeonType, ElementType element, EquipmentPartType partA, EquipmentPartType partB);
            void OnClickChallengeBookmark(DungeonType dungeonType);
        }

        private const int PartPickCount = 2;
        private const float PanelHeight = 940f;
        private const float PickHeight = 210f;

        [SerializeField] private RectTransform _panel;
        [SerializeField] private CButton _closeButton;
        [SerializeField] private Image _icon;
        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private TextMeshProUGUI _weekday;
        [SerializeField] private TextMeshProUGUI _rule;
        [SerializeField] private TextMeshProUGUI _best;
        [SerializeField] private Image _rewardIcon;
        [SerializeField] private TextMeshProUGUI _rewardLabel;
        [SerializeField] private GameObject _pickRoot;
        [SerializeField] private TextMeshProUGUI _pickTitle;
        [SerializeField] private DungeonChoiceChipComponent[] _chipArray;
        [SerializeField] private Image _bookmarkIcon;
        [SerializeField] private TextMeshProUGUI _bookmarkCount;
        [SerializeField] private TextMeshProUGUI _reset;
        [SerializeField] private CButton _bookmarkButton;
        [SerializeField] private CButton _enterButton;
        [SerializeField] private TextMeshProUGUI _enterLabel;
        [SerializeField] private CButton _sweepButton;
        [SerializeField] private TextMeshProUGUI _sweepLabel;

        private readonly List<ElementType> _elementList = new List<ElementType>(7);
        private readonly List<EquipmentPartType> _partList = new List<EquipmentPartType>(6);
        private readonly List<EquipmentPartType> _pickedList = new List<EquipmentPartType>(2);

        private IListener _listener;
        private DungeonType _dungeonType;
        private ElementType _element;
        private bool _fixed;
        private int _resetSecond = -1;

        public RectTransform CloseRect => (RectTransform)_closeButton.transform;

        public RectTransform EnterRect => (RectTransform)_enterButton.transform;

        protected override void Awake()
        {
            base.Awake();
            _closeButton.onClick.AddListener(Close);
            _enterButton.onClick.AddListener(HandleEnterClicked);
            _sweepButton.onClick.AddListener(HandleSweepClicked);
            _bookmarkButton.onClick.AddListener(() => _listener?.OnClickChallengeBookmark(_dungeonType));
            for(int i = 0; i < _chipArray.Length; ++i)
            {
                _chipArray[i].OnClicked += HandleChipClicked;
            }
        }

        public void Open(IListener listener, DungeonType dungeonType)
        {
            _listener = listener;
            _dungeonType = dungeonType;
            _pickedList.Clear();
            _element = ElementType.None;
            OpenInternal(null, Refresh);
        }

        void ILanguageRefresh.RefreshLanguage()
        {
            Refresh();
        }

        protected override void OnClose()
        {
            _listener = null;
            base.OnClose();
        }

        public void Refresh()
        {
            var row = DungeonHelper.Get(_dungeonType);
            var manager = GameManager.Instance.DungeonMgr;
            var rule = GameRoot.Instance.DungeonRuleDataContainer.Of(_dungeonType);
            _icon.sprite = DungeonHelper.Icon(row);
            _title.SetText(row.Name);
            _weekday.SetText(Localization.GetString(WeekdayKey(DungeonManager.Today())));
            _rule.SetText(rule.TimeLimitSeconds > 0
                ? Localization.GetString(LocalKey.Dungeon_RuleTimed, rule.TimeLimitSeconds)
                : Localization.GetString(LocalKey.Dungeon_RuleEndless));
            ApplyReward();
            ApplyPick(manager);
            ApplyBest(manager);
            _bookmarkIcon.sprite = DungeonHelper.BookmarkIcon(_dungeonType);
            _bookmarkCount.SetText(Localization.GetString(LocalKey.Dungeon_BookmarkLeft, DungeonHelper.BookmarkName(_dungeonType), DungeonHelper.Bookmarks(_dungeonType)));
            _resetSecond = -1;
            ApplyReset();
            ApplyEnter();
        }

        void IWindowUpdate.OnUpdate(float deltaTime)
        {
            ApplyReset();
        }

        void IWindowUpdate.OnFixedUpdate(float fixedDeltaTime)
        {
        }

        private void ApplyReset()
        {
            var remaining = DungeonHelper.RefillRemaining();
            var second = (int)remaining.TotalSeconds;
            if (second == _resetSecond)
            {
                return;
            }
            _resetSecond = second;
            _reset.SetText(Localization.GetString(LocalKey.Dungeon_ResetIn, UIFormat.Clock(remaining)));
        }

        private void ApplyReward()
        {
            switch (_dungeonType)
            {
                case DungeonType.Gold:
                    _rewardIcon.sprite = CurrencyHelper.GetIcon(CurrencyType.Gold);
                    _rewardLabel.SetText(Localization.GetString(LocalKey.Dungeon_RewardGold));
                    break;
                case DungeonType.Element:
                    _rewardIcon.sprite = CurrencyHelper.GetIcon(EconomyManager.ClawShardOf(_element != ElementType.None ? _element : FirstOpenElement()));
                    _rewardLabel.SetText(Localization.GetString(LocalKey.Dungeon_RewardClaw));
                    break;
                default:
                    _rewardIcon.sprite = EquipmentHelper.TicketIcon(EquipmentHelper.PartList[0]);
                    _rewardLabel.SetText(Localization.GetString(LocalKey.Dungeon_RewardTicket));
                    break;
            }
        }

        private ElementType FirstOpenElement()
        {
            var open = GameManager.Instance.DungeonMgr.OpenElements();
            return open.Count > 0 ? open[0] : ElementType.Fire;
        }

        private void ApplyPick(DungeonManager manager)
        {
            _elementList.Clear();
            _partList.Clear();
            var count = 0;
            var title = string.Empty;
            _fixed = true;
            if (_dungeonType == DungeonType.Element)
            {
                var open = manager.OpenElements();
                for(int i = 0; i < open.Count; ++i)
                {
                    _elementList.Add(open[i]);
                }
                count = _elementList.Count;
                _fixed = count <= 1;
                if (_element == ElementType.None || _elementList.Contains(_element) == false)
                {
                    _element = count > 0 ? _elementList[0] : ElementType.None;
                }
                title = Localization.GetString(_fixed ? LocalKey.Dungeon_TodayOpen : LocalKey.Dungeon_PickElement);
            }
            else if (_dungeonType == DungeonType.Equipment)
            {
                if (DungeonManager.IsSunday())
                {
                    var all = EquipmentHelper.PartList;
                    for(int i = 0; i < all.Count; ++i)
                    {
                        _partList.Add(all[i]);
                    }
                    _fixed = false;
                    title = Localization.GetString(LocalKey.Dungeon_PickParts);
                }
                else
                {
                    var open = manager.OpenParts();
                    for(int i = 0; i < open.Count; ++i)
                    {
                        _partList.Add(open[i]);
                    }
                    title = Localization.GetString(LocalKey.Dungeon_BoostedPart);
                }
                count = _partList.Count;
            }
            _pickRoot.SetActive(count > 0);
            _panel.sizeDelta = new Vector2(_panel.sizeDelta.x, count > 0 ? PanelHeight : PanelHeight - PickHeight);
            _pickTitle.SetText(title);
            for(int i = 0; i < _chipArray.Length; ++i)
            {
                var visible = i < count;
                _chipArray[i].gameObject.SetActive(visible);
                if (visible == false)
                {
                    continue;
                }
                if (_dungeonType == DungeonType.Element)
                {
                    _chipArray[i].SetElement(i, _elementList[i], ElementHelper.Get(_elementList[i]).Name);
                }
                else
                {
                    _chipArray[i].SetPart(i, EquipmentHelper.Icon(_partList[i]), EquipmentHelper.Name(_partList[i]));
                }
            }
            ApplyChecks();
        }

        private void ApplyChecks()
        {
            var on = ColorHelper.Get(ColorType.HologramSelected);
            var off = ColorHelper.Get(ColorType.FrameLine);
            for(int i = 0; i < _chipArray.Length; ++i)
            {
                if (_chipArray[i].gameObject.activeSelf == false)
                {
                    continue;
                }
                bool selected;
                if (_dungeonType == DungeonType.Element)
                {
                    selected = _elementList[i] == _element;
                }
                else
                {
                    selected = _fixed || DungeonManager.IsSunday() == false || _pickedList.Contains(_partList[i]);
                }
                _chipArray[i].SetChecked(selected, selected ? on : off);
            }
        }

        private void ApplyBest(DungeonManager manager)
        {
            var element = _dungeonType == DungeonType.Element ? _element : ElementType.None;
            var tier = manager.BestTier(_dungeonType, element);
            _best.SetText(tier > 0
                ? Localization.GetString(LocalKey.Dungeon_BestTier, tier)
                : Localization.GetString(LocalKey.Dungeon_NoRecord));
        }

        private void ApplyEnter()
        {
            _enterLabel.SetText(Localization.GetString(LocalKey.Dungeon_Enter));
            var ready = true;
            if (_dungeonType == DungeonType.Equipment && DungeonManager.IsSunday())
            {
                ready = _pickedList.Count == PartPickCount;
            }
            else if (_dungeonType == DungeonType.Element)
            {
                ready = _element != ElementType.None;
            }
            _enterButton.interactable = ready;
            var manager = GameManager.Instance.DungeonMgr;
            _sweepLabel.SetText(Localization.GetString(LocalKey.Dungeon_SweepCost, manager.SweepCost(_dungeonType)));
            if (ready == false)
            {
                _sweepButton.interactable = false;
                return;
            }
            PickedParts(out var partA, out var partB);
            _sweepButton.interactable = manager.CanSweep(_dungeonType, _element, partA, partB);
        }

        private void HandleChipClicked(int index)
        {
            if (_fixed)
            {
                return;
            }
            if (_dungeonType == DungeonType.Element)
            {
                _element = _elementList[index];
                ApplyReward();
                ApplyBest(GameManager.Instance.DungeonMgr);
            }
            else
            {
                var part = _partList[index];
                if (_pickedList.Remove(part) == false)
                {
                    if (_pickedList.Count >= PartPickCount)
                    {
                        _pickedList.RemoveAt(0);
                    }
                    _pickedList.Add(part);
                }
            }
            ApplyChecks();
            ApplyEnter();
        }

        private void PickedParts(out EquipmentPartType partA, out EquipmentPartType partB)
        {
            partA = EquipmentHelper.PartList[0];
            partB = partA;
            if (_dungeonType != DungeonType.Equipment)
            {
                return;
            }
            if (DungeonManager.IsSunday())
            {
                partA = _pickedList[0];
                partB = _pickedList[1];
            }
            else if (_partList.Count > 0)
            {
                partA = _partList[0];
                partB = partA;
            }
        }

        private void HandleEnterClicked()
        {
            PickedParts(out var partA, out var partB);
            _listener?.OnClickChallengeEnter(_dungeonType, _element, partA, partB);
        }

        private void HandleSweepClicked()
        {
            PickedParts(out var partA, out var partB);
            _listener?.OnClickChallengeSweep(_dungeonType, _element, partA, partB);
        }

        public static LocalKey WeekdayKey(WeekdayType day)
        {
            switch (day)
            {
                case WeekdayType.Monday: return LocalKey.Weekday_Monday;
                case WeekdayType.Tuesday: return LocalKey.Weekday_Tuesday;
                case WeekdayType.Wednesday: return LocalKey.Weekday_Wednesday;
                case WeekdayType.Thursday: return LocalKey.Weekday_Thursday;
                case WeekdayType.Friday: return LocalKey.Weekday_Friday;
                case WeekdayType.Saturday: return LocalKey.Weekday_Saturday;
                default: return LocalKey.Weekday_Sunday;
            }
        }
    }
}
