using System.Collections.Generic;
using Game.Core;
using Game.System;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class SkillCardDetailPopup : BaseWindow, ILanguageRefresh, IRecyclableScrollDataSource
    {
        public static readonly WindowKey<SkillCardDetailPopup> Key =
            new WindowKey<SkillCardDetailPopup>("UI/Popup/SkillCardDetailPopup");

        public interface IListener
        {
            void OnClickLevelUp(AugmentKindType kindType);
            void OnClickEquip(AugmentKindType kindType);
            void OnTapNode(Vector2 screenPoint, string title, string description);
        }

        [SerializeField] private CButton _closeButton;
        [SerializeField] private Image _icon;
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private TextMeshProUGUI _level;
        [SerializeField] private TextMeshProUGUI _description;
        [SerializeField] private TextMeshProUGUI _shards;
        [SerializeField] private RecyclableGrid _augmentScroll;
        [SerializeField] private CButton _levelUpButton;
        [SerializeField] private RedDotComponent _levelUpRedDot;
        [SerializeField] private CostLabelComponent _levelUpLabel;
        [SerializeField] private TextMeshProUGUI _source;
        [SerializeField] private CButton _equipButton;
        [SerializeField] private TextMeshProUGUI _equipLabel;
        [SerializeField] private UIColorList _equipColors;
        [SerializeField] private SkillComboLineComponent[] _comboLineArray;

        private List<SkillAugmentRowEntry> _rowEntryList = new List<SkillAugmentRowEntry>(6);
        private List<SkillComboEntry> _comboEntryList = new List<SkillComboEntry>(2);
        private bool _augmentScrollReady;
        private AugmentKindType _kind;
        private IListener _listener;

        protected override void Awake()
        {
            base.Awake();
            _closeButton.onClick.AddListener(Close);
            _levelUpButton.onClick.AddListener(HandleLevelUp);
            _equipButton.onClick.AddListener(HandleEquip);
        }

        public void Open(IListener listener, AugmentKindType kindType)
        {
            _listener = listener;
            _kind = kindType;
            OpenInternal(null, OpenRefresh);
        }

        private void OpenRefresh()
        {
            Refresh();
            _augmentScroll.ScrollToIndex(0);
        }

        protected override void OnClose()
        {
            _listener = null;
            base.OnClose();
        }

        void ILanguageRefresh.RefreshLanguage()
        {
            Refresh();
        }

        public AugmentKindType Kind => _kind;

        public RectTransform EquipRect => (RectTransform)_equipButton.transform;

        public RectTransform LevelUpRect => (RectTransform)_levelUpButton.transform;

        public RectTransform CloseRect => (RectTransform)_closeButton.transform;

        public void Refresh()
        {
            _icon.sprite = SkillCardHelper.Icon(_kind);
            _name.text = SkillCardHelper.Name(_kind);
            _level.text = SkillCardHelper.LevelText(_kind);
            _description.text = SkillCardHelper.Description(_kind);
            _shards.text = SkillCardHelper.ShardText(_kind);
            if (SkillCardHelper.IsMaxLevel(_kind))
            {
                _levelUpLabel.SetText(Localization.GetString(LocalKey.Public_MaxLevel));
            }
            else
            {
                _levelUpLabel.SetCost(LocalKey.Public_LevelUp, CurrencyType.Gold, (double)SkillCardHelper.LevelUpGold(_kind));
            }
            _levelUpButton.interactable = SkillCardHelper.CanPressLevelUp(_kind);
            _levelUpButton.SetLooksDisabled(SkillCardHelper.CanAffordLevelUp(_kind) == false);
            var owned = SkillCardHelper.IsOwned(_kind);
            _levelUpButton.gameObject.SetActive(owned);
            _levelUpRedDot.SetVisible(NoticeHelper.SkillCardLevelUp(_kind));
            _source.gameObject.SetActive(owned == false);
            _source.text = owned ? string.Empty : SkillCardHelper.SourceText(_kind);
            var pending = SkillCardHelper.IsPending(_kind);
            _equipLabel.text = Localization.GetString(LocalKey.Public_Acquire);
            _equipColors.Set("Acquire");
            _equipButton.interactable = pending;
            ApplyWeapon();
            SkillCardHelper.BuildCombos(_kind, _comboEntryList);
            for(int i = 0; i < _comboLineArray.Length; ++i)
            {
                _comboLineArray[i].gameObject.SetActive(i < _comboEntryList.Count);
                if (i < _comboEntryList.Count)
                {
                    _comboLineArray[i].SetData(_comboEntryList[i]);
                }
            }

            SkillCardHelper.BuildAugments(_kind, _rowEntryList);
            if (_augmentScrollReady == false)
            {
                _augmentScrollReady = true;
                _augmentScroll.Initialize(this);
                return;
            }
            _augmentScroll.Reload();
        }

        private void ApplyWeapon()
        {
            var owner = ExclusiveWeapons.ElpisOf(_kind);
            _equipButton.gameObject.SetActive(owner == 0 && SkillCardHelper.IsPending(_kind));
            if (owner == 0)
            {
                return;
            }
            var weapon = ExclusiveWeapons.Of(owner);
            _icon.sprite = SpriteLoaders.Instance.Get(weapon.IconPath);
            _name.text = weapon.Name;
            _description.text = Localization.GetString(LocalKey.ExclusiveWeapon_Grants, SkillCardHelper.Name(_kind)) + "\n" + weapon.Story;
            var cards = GameManager.Instance.SkillCardMgr;
            _shards.text = Localization.GetString(LocalKey.ExclusiveWeapon_Shards, cards.ShardsOf(_kind),
                cards.IsMaxLevel(_kind) ? 0 : cards.LevelUpShards(_kind));
            _source.gameObject.SetActive(false);
        }

        int IRecyclableScrollDataSource.GetItemCount()
        {
            return _rowEntryList.Count;
        }

        void IRecyclableScrollDataSource.CreateCell(IRecyclableItem cell, int index)
        {
            var row = cell as SkillAugmentRowComponent;
            if (row == null || index < 0 || index >= _rowEntryList.Count)
            {
                return;
            }
            row.SetData(_rowEntryList[index]);
            row.OnTapName -= HandleTapNode;
            row.OnTapName += HandleTapNode;
        }

        private void HandleTapNode(SkillAugmentRowEntry entry, Vector2 screenPoint)
        {
            _listener?.OnTapNode(screenPoint, entry.TapTitle, entry.TapDescription);
        }

        private void HandleLevelUp()
        {
            _listener?.OnClickLevelUp(_kind);
        }

        private void HandleEquip()
        {
            _listener?.OnClickEquip(_kind);
        }
    }
}
