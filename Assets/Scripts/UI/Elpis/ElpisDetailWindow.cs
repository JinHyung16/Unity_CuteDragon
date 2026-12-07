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
    public class ElpisDetailWindow : BaseWindow, ILanguageRefresh
    {
        public static readonly WindowKey<ElpisDetailWindow> Key = new WindowKey<ElpisDetailWindow>("UI/Windows/ElpisDetailWindow");

        public interface IListener
        {
            void OnClickLocked(SystemUnlockType unlockType);
            void OnClickEquipment(EquipmentPartType part);
            void OnClickWeapon(int id);
            void OnClickWeaponNode(Vector2 screenPoint, Sprite icon, string nameText, string descText);
            void OnClickEquipAt(int slot, int id);
            void OnClickUnequipAt(int slot);
            void OnClickInfo(int id);
            void OnClickLevelUp(int id);
            void OnClickStarUp(int id);
            void OnClickEquip(int id);
            void OnClickAcquire(int id);
            void OnClickNeighbor(int id, int direction);
        }

        [SerializeField] private Image _backdrop;
        [SerializeField] private Image _elpisArt;
        [SerializeField] private ElpisSummaryComponent _summary;
        [SerializeField] private GameObject _seatBadge;
        [SerializeField] private TextMeshProUGUI _seatLabel;
        [SerializeField] private CButton _prevButton;
        [SerializeField] private CButton _nextButton;

        [SerializeField] private CButton _detailButton;
        [SerializeField] private TextMeshProUGUI _detailLabel;
        [SerializeField] private RedDotComponent _detailRedDot;
        [SerializeField] private RedDotComponent _acquireRedDot;
        [SerializeField] private RedDotComponent _levelUpRedDot;
        [SerializeField] private RedDotComponent _starUpRedDot;

        [SerializeField] private EquipmentPartComponent _weaponSlot;
        [SerializeField] private EquipmentPartComponent[] _skillNodeArray;
        [SerializeField] private TextMeshProUGUI _skillTitle;
        [SerializeField] private GameObject _skillPlate;
        [SerializeField] private RectTransform _partRoot;
        [SerializeField] private RectTransform _partRootRight;

        [SerializeField] private GameObject _actionRow;
        [SerializeField] private GameObject _getConditionPlate;
        [SerializeField] private TextMeshProUGUI _getConditionLabel;
        [SerializeField] private CButton _acquireButton;
        [SerializeField] private CButton _levelUpButton;
        [SerializeField] private CostLabelComponent _levelUpLabel;
        [SerializeField] private CButton _starUpButton;
        [SerializeField] private TextMeshProUGUI _starUpLabel;
        [SerializeField] private CButton _equipButton;
        [SerializeField] private TextMeshProUGUI _equipLabel;
        [SerializeField] private GameObject _slotPicker;
        [SerializeField] private CButton _slotPickerBlocker;
        [SerializeField] private CButton _slotMainButton;
        [SerializeField] private CButton _slotLeftButton;
        [SerializeField] private CButton _slotRightButton;

        private const int PartsPerSide = 3;

        private readonly List<EquipmentPartComponent> _partList = new List<EquipmentPartComponent>(6);
        private readonly List<SkillBreakthroughData> _nodeList = new List<SkillBreakthroughData>(3);
        private Sprite _nodeFallback;
        private int _id;
        private IListener _listener;

        public int ElpisId => _id;

        public RectTransform LevelUpRect => (RectTransform)_levelUpButton.transform;

        public RectTransform EquipRect => (RectTransform)_equipButton.transform;

        public RectTransform AcquireRect => (RectTransform)_acquireButton.transform;

        public RectTransform WeaponRect => (RectTransform)_weaponSlot.transform;

        public RectTransform SlotMainRect => (RectTransform)_slotMainButton.transform;

        public RectTransform SlotLeftRect => (RectTransform)_slotLeftButton.transform;

        public RectTransform SlotRightRect => (RectTransform)_slotRightButton.transform;

        public bool SlotPickerOpen => _slotPicker.activeInHierarchy;

        protected override void Awake()
        {
            base.Awake();

            _detailButton.onClick.AddListener(() => _listener?.OnClickInfo(_id));
            _prevButton.onClick.AddListener(() => _listener?.OnClickNeighbor(_id, -1));
            _nextButton.onClick.AddListener(() => _listener?.OnClickNeighbor(_id, 1));
            _levelUpButton.onClick.AddListener(() => _listener?.OnClickLevelUp(_id));
            _starUpButton.onClick.AddListener(() => _listener?.OnClickStarUp(_id));
            _equipButton.onClick.AddListener(HandleEquipClicked);
            _slotPickerBlocker.onClick.AddListener(() => SetSlotPickerVisible(false));
            _slotMainButton.onClick.AddListener(() => HandleSlotPicked(FormationComponent.MainSlot));
            _slotLeftButton.onClick.AddListener(() => HandleSlotPicked(0));
            _slotRightButton.onClick.AddListener(() => HandleSlotPicked(1));
            _acquireButton.onClick.AddListener(() => _listener?.OnClickAcquire(_id));
            _weaponSlot.OnClicked += _ => HandleWeaponClicked();
            for(int i = 0; i < _skillNodeArray.Length; ++i)
            {
                var index = i;
                _skillNodeArray[i].OnClicked += _ => HandleNodeClicked(index);
            }
        }

        protected override void OnClose()
        {
            ReleaseParts();
            base.OnClose();
            _listener = null;
        }

        public void Open(IListener listener, int id)
        {
            _listener = listener;
            _id = id;
            if (IsOpen())
            {
                Refresh();
                return;
            }
            OpenInternal(null, Refresh);
        }

        void ILanguageRefresh.RefreshLanguage()
        {
            Refresh();
        }

        public void Refresh()
        {
            var elpis = ElpisHelper.Get(_id);
            if (elpis == null)
            {
                return;
            }
            SetSlotPickerVisible(false);
            RefreshParts();
            var tint = ElementHelper.Tint(ElementHelper.Get(ElementHelper.ElpisElement(elpis.Id)));
            tint.a = _backdrop.color.a;
            _backdrop.color = tint;
            _elpisArt.sprite = ElpisHelper.IllustrationOf(elpis.Id);
            _summary.SetData(elpis);
            ApplySeat(elpis.Id);
            ApplyGrowth(elpis);
            ApplyWeapon(elpis.Id);
        }

        public void RefreshCurrency()
        {
            var elpis = ElpisHelper.Get(_id);
            if (elpis == null)
            {
                return;
            }
            var parts = EquipmentHelper.PartList;
            for(int i = 0; i < _partList.Count && i < parts.Count; ++i)
            {
                _partList[i].SetData(EquipmentHelper.Part(parts[i]));
            }
            ApplyGrowth(elpis);
            ApplyWeapon(elpis.Id);
        }

        public RectTransform PartRect(EquipmentPartType part)
        {
            for(int i = 0; i < _partList.Count; ++i)
            {
                if (_partList[i].Part == part && _partList[i].gameObject.activeInHierarchy)
                {
                    return (RectTransform)_partList[i].transform;
                }
            }
            return null;
        }

        private void RefreshParts()
        {
            ReleaseParts();
            var locked = IsLockShown(SystemUnlockType.Equipment);
            var parts = EquipmentHelper.PartList;
            for(int i = 0; i < parts.Count; ++i)
            {
                var part = EquipmentPartComponent.Auto.CreateForUI(i < PartsPerSide ? _partRoot : _partRootRight);
                part.SetData(EquipmentHelper.Part(parts[i]));
                part.SetLocked(locked);
                part.OnClicked += HandleEquipmentClicked;
                _partList.Add(part);
            }
        }

        private void ReleaseParts()
        {
            for(int i = 0; i < _partList.Count; ++i)
            {
                EquipmentPartComponent.Auto.Release(_partList[i]);
            }
            _partList.Clear();
        }

        private static bool IsLockShown(SystemUnlockType unlockType)
        {
            return unlockType != SystemUnlockType.None && SystemUnlockHelper.IsLockShown(unlockType);
        }

        private static bool IsLocked(SystemUnlockType unlockType)
        {
            return unlockType != SystemUnlockType.None && SystemUnlockHelper.IsUnlocked(unlockType) == false;
        }

        private void ApplySeat(int elpisId)
        {
            var seat = SeatName(elpisId);
            _seatBadge.SetActive(seat != null);
            if (seat != null)
            {
                _seatLabel.SetText(Localization.GetString(LocalKey.Elpis_EquippedAt, seat));
            }
        }

        private void ApplyWeapon(int elpisId)
        {
            var weapon = ExclusiveWeapons.Of(elpisId);
            _weaponSlot.gameObject.SetActive(weapon != null);
            if (weapon == null)
            {
                SetNodesVisible(false);
                return;
            }
            var kind = ExclusiveWeapons.SkillOf(elpisId);
            var cards = GameManager.Instance.SkillCardMgr;
            ApplyNodes(kind, cards.LevelOf(kind), SpriteLoaders.Instance.Get(weapon.IconPath));
            _weaponSlot.SetData(new EquipmentPartEntry
            {
                Icon = SpriteLoaders.Instance.Get(weapon.IconPath),
                Level = Localization.GetString(LocalKey.Public_Level, cards.LevelOf(kind)),
                Upgradable = NoticeHelper.WeaponUpgradable(elpisId),
            });
            _weaponSlot.SetLocked(IsLockShown(SystemUnlockType.ExclusiveWeapon));
        }

        private void SetNodesVisible(bool visible)
        {
            _skillPlate.SetActive(visible);
            for(int i = 0; i < _skillNodeArray.Length; ++i)
            {
                _skillNodeArray[i].gameObject.SetActive(visible);
            }
        }

        private void ApplyNodes(AugmentKindType kind, int level, Sprite fallback)
        {
            _nodeList.Clear();
            _nodeFallback = fallback;
            _skillPlate.SetActive(true);
            _skillTitle.SetText(Localization.GetString(LocalKey.ExclusiveWeapon_SkillTitle));
            var rows = GameRoot.Instance.SkillBreakthroughDataContainer.GetSkill(kind);
            for(int i = 0; i < rows.Count; ++i)
            {
                if (rows[i].UnlockLevel > 0)
                {
                    _nodeList.Add(rows[i]);
                }
            }
            _nodeList.Sort((a, b) => a.UnlockLevel.CompareTo(b.UnlockLevel));
            for(int i = 0; i < _skillNodeArray.Length; ++i)
            {
                var has = i < _nodeList.Count;
                _skillNodeArray[i].gameObject.SetActive(has);
                if (has == false)
                {
                    continue;
                }
                _skillNodeArray[i].SetData(new EquipmentPartEntry
                {
                    Icon = NodeIcon(_nodeList[i], fallback),
                    Level = Localization.GetString(LocalKey.Public_Level, _nodeList[i].UnlockLevel),
                });
                _skillNodeArray[i].SetLocked(false);
            }
        }

        private void HandleNodeClicked(int index)
        {
            if (index >= _nodeList.Count)
            {
                return;
            }
            var row = _nodeList[index];
            _listener?.OnClickWeaponNode(TooltipPopup.ScreenPointOf((RectTransform)_skillNodeArray[index].transform), NodeIcon(row, _nodeFallback), row.Name, row.Description);
        }

        private static Sprite NodeIcon(SkillBreakthroughData row, Sprite fallback)
        {
            var icon = string.IsNullOrEmpty(row.IconPath) ? null : SpriteLoaders.Instance.Get(row.IconPath);
            return icon != null ? icon : fallback;
        }

        private void ApplyGrowth(ElpisData elpis)
        {
            var owned = ElpisHelper.IsOwned(elpis.Id);
            var pending = GameManager.Instance.ElpisMgr.IsPending(elpis.Id);
            _actionRow.SetActive(owned);
            _acquireButton.gameObject.SetActive(pending);
            _acquireRedDot.SetVisible(pending);
            _getConditionPlate.SetActive(owned == false && pending == false);
            if (owned == false && pending == false)
            {
                _getConditionLabel.SetText(ElpisHelper.GetConditionText(elpis.Id));
            }
            _detailLabel.SetText(Localization.GetString(LocalKey.Detail_Button));
            _detailRedDot.SetVisible(GameManager.Instance.ElpisMgr.HasUnreadBond(elpis.Id));
            if (owned == false)
            {
                return;
            }
            ApplyLevelUp(elpis.Id);
            ApplyStarUp(elpis.Id);
            ApplyEquip(elpis.Id);
        }

        private void ApplyLevelUp(int elpisId)
        {
            var capped = ElpisHelper.GetLevel(elpisId) >= ElpisHelper.GetLevelCap(elpisId);
            _levelUpButton.interactable = capped == false;
            _levelUpRedDot.SetVisible(ElpisHelper.CanLevelUp(elpisId));
            if (capped)
            {
                _levelUpLabel.SetText(Localization.GetString(LocalKey.Public_MaxLevel));
                return;
            }
            _levelUpLabel.SetCost(LocalKey.Elpis_LevelUpButton, CurrencyType.Gold, (double)ElpisHelper.GetLevelUpCost(elpisId));
        }

        private void ApplyStarUp(int elpisId)
        {
            var goal = ElpisHelper.GetShardGoal(elpisId);
            var maxed = goal == 0;
            _starUpButton.interactable = maxed == false && ElpisHelper.CanStarUp(elpisId);
            _starUpRedDot.SetVisible(_starUpButton.interactable);
            _starUpLabel.text = maxed
                ? Localization.GetString(LocalKey.Elpis_StarMax)
                : Localization.GetString(LocalKey.Elpis_StarUp, UIFormat.HaveOnButton(ElpisHelper.GetShards(elpisId), goal), goal, ElpisHelper.StarUpGoldText(elpisId));
        }

        private void ApplyEquip(int elpisId)
        {
            var seat = SeatName(elpisId);
            var sub = SubSlotOf(elpisId);
            _equipButton.interactable = seat == null || sub >= 0;
            _equipLabel.text = sub >= 0
                ? Localization.GetString(LocalKey.Public_Unequip)
                : seat == null
                    ? Localization.GetString(LocalKey.Public_Equip)
                    : Localization.GetString(LocalKey.Elpis_EquippedAt, seat);
        }

        private static int SubSlotOf(int elpisId)
        {
            var elpis = GameManager.Instance.ElpisMgr;
            if (elpis.SquadOpen == false)
            {
                return -1;
            }
            for(int slot = 0; slot < ElpisManager.SubSlotCount; ++slot)
            {
                if (elpis.SubAt(slot) == elpisId)
                {
                    return slot;
                }
            }
            return -1;
        }

        private static string SeatName(int elpisId)
        {
            var elpis = GameManager.Instance.ElpisMgr;
            if (elpisId == elpis.EquippedId)
            {
                return Localization.GetString(LocalKey.Formation_Main);
            }
            if (elpis.SquadOpen == false)
            {
                return null;
            }
            if (elpisId == elpis.SubAt(0))
            {
                return Localization.GetString(LocalKey.Formation_SlotLeft);
            }
            if (elpisId == elpis.SubAt(1))
            {
                return Localization.GetString(LocalKey.Formation_SlotRight);
            }
            return null;
        }

        private const float PickerGap = 10f;

        private void HandleEquipClicked()
        {
            var sub = SubSlotOf(_id);
            if (sub >= 0)
            {
                _listener?.OnClickUnequipAt(sub);
                return;
            }
            if (GameManager.Instance.ElpisMgr.SquadOpen == false)
            {
                _listener?.OnClickEquip(_id);
                return;
            }
            SetSlotPickerVisible(true);
        }

        private void HandleSlotPicked(int slot)
        {
            SetSlotPickerVisible(false);
            _listener?.OnClickEquipAt(slot, _id);
        }

        private void SetSlotPickerVisible(bool visible)
        {
            _slotPicker.SetActive(visible);
            _slotPickerBlocker.gameObject.SetActive(visible);
            if (visible)
            {
                PlaceSlotPicker();
            }
        }

        private void PlaceSlotPicker()
        {
            var picker = (RectTransform)_slotPicker.transform;
            var button = (RectTransform)_equipButton.transform;
            picker.pivot = new Vector2(0.5f, 0f);
            var top = button.TransformPoint(new Vector3(button.rect.center.x, button.rect.yMax, 0f));
            picker.position = top + Vector3.up * (PickerGap * picker.lossyScale.y);
        }

        private void HandleWeaponClicked()
        {
            if (IsLocked(SystemUnlockType.ExclusiveWeapon))
            {
                _listener?.OnClickLocked(SystemUnlockType.ExclusiveWeapon);
                return;
            }
            _listener?.OnClickWeapon(_id);
        }

        private void HandleEquipmentClicked(EquipmentPartType part)
        {
            if (IsLocked(SystemUnlockType.Equipment))
            {
                _listener?.OnClickLocked(SystemUnlockType.Equipment);
                return;
            }
            _listener?.OnClickEquipment(part);
        }
    }
}
