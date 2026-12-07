using System.Collections.Generic;
using Game.UIFramework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class EquipmentPopup : BaseWindow, ILanguageRefresh, IRecyclableScrollDataSource
    {
        public static readonly WindowKey<EquipmentPopup> Key = new WindowKey<EquipmentPopup>("UI/Popup/EquipmentPopup");

        public interface IListener
        {
            void OnClickUpgrade(EquipmentPartType part);
            void OnClickUpgradeAll();
            void OnClickMergeAll();
            void OnClickInventoryCore(EquipmentPartType part, int coreId);
            void OnClickSocketCore(int coreId);
            void OnClickCoreLock(int coreId);
        }

        [SerializeField] private CButton _closeButton;
        [SerializeField] private Image _partIcon;
        [SerializeField] private TextMeshProUGUI _partName;
        [SerializeField] private TextMeshProUGUI _partLevel;
        [SerializeField] private TextMeshProUGUI _partAttack;
        [SerializeField] private Image _ticketIcon;
        [SerializeField] private Image _goldIcon;
        [SerializeField] private TextMeshProUGUI _ticketCost;
        [SerializeField] private TextMeshProUGUI _goldCost;
        [SerializeField] private GameObject _costRoot;
        [SerializeField] private CButton _upgradeButton;
        [SerializeField] private RedDotComponent _upgradeRedDot;
        [SerializeField] private CButton _upgradeAllButton;
        [SerializeField] private RedDotComponent _upgradeAllRedDot;
        [SerializeField] private RectTransform _socketRoot;
        [SerializeField] private RecyclableGrid _coreScroll;
        [SerializeField] private GameObject _coreEmpty;
        [SerializeField] private CButton _mergeAllButton;

        private readonly List<CoreCellComponent> _socketList = new List<CoreCellComponent>(5);
        private readonly List<CoreEntry> _coreList = new List<CoreEntry>(32);
        private bool _coreScrollReady;
        private EquipmentPartType _selected;
        private IListener _listener;

        public EquipmentPartType Selected => _selected;

        public RectTransform CloseRect => (RectTransform)_closeButton.transform;

        public RectTransform FirstCoreRect
        {
            get
            {
                var content = _coreScroll.content;
                for(int i = 0; i < content.childCount; ++i)
                {
                    var core = content.GetChild(i);
                    if (core.gameObject.activeInHierarchy && core.GetComponent<CoreCellComponent>() != null)
                    {
                        return (RectTransform)core;
                    }
                }
                return null;
            }
        }

        protected override void Awake()
        {
            base.Awake();
            _closeButton.onClick.AddListener(Close);
            _upgradeButton.onClick.AddListener(() => _listener?.OnClickUpgrade(_selected));
            _upgradeAllButton.onClick.AddListener(() => _listener?.OnClickUpgradeAll());
            _mergeAllButton.onClick.AddListener(() => _listener?.OnClickMergeAll());
        }

        public void Open(IListener listener, EquipmentPartType part)
        {
            _listener = listener;
            _selected = part;
            OpenInternal(null, Refresh);
        }

        protected override void OnClose()
        {
            ReleaseAll();
            _listener = null;
            base.OnClose();
        }

        void ILanguageRefresh.RefreshLanguage()
        {
            Refresh();
        }

        public void Refresh()
        {
            ReleaseAll();
            var maxed = EquipmentHelper.IsMaxed(_selected);
            _partIcon.sprite = EquipmentHelper.Icon(_selected);
            _partName.SetText(EquipmentHelper.Name(_selected));
            _partLevel.SetText(EquipmentHelper.LevelText(_selected));
            _partAttack.SetText(EquipmentHelper.StatText(_selected));
            _costRoot.SetActive(maxed == false);
            _upgradeButton.interactable = maxed == false;
            _upgradeButton.SetLooksDisabled(EquipmentHelper.CanUpgrade(_selected) == false);
            _upgradeAllButton.SetLooksDisabled(EquipmentHelper.AnyUpgradable() == false);
            _mergeAllButton.SetLooksDisabled(EquipmentHelper.AnyMergeable() == false);
            _upgradeRedDot.SetVisible(EquipmentHelper.Part(_selected).Upgradable);
            _upgradeAllRedDot.SetVisible(NoticeHelper.EquipmentUpgradable());
            if (maxed == false)
            {
                _ticketIcon.sprite = EquipmentHelper.TicketIcon(_selected);
                _ticketCost.SetText(EquipmentHelper.TicketText(_selected));
                _goldCost.SetText(EquipmentHelper.GoldText(_selected));
                var ticket = Game.System.EquipmentManager.TicketOf(_selected);
                ItemInfoTap.Attach(_ticketIcon, ticket);
                ItemInfoTap.Attach(_ticketCost, ticket);
                ItemInfoTap.Attach(_goldIcon, CurrencyType.Gold);
                ItemInfoTap.Attach(_goldCost, CurrencyType.Gold);
            }

            for(int socket = 1; socket <= Game.System.EquipmentManager.SocketCount; ++socket)
            {
                var cell = CoreCellComponent.Auto.CreateForUI(_socketRoot);
                cell.SetData(EquipmentHelper.Socket(_selected, socket));
                cell.OnClicked += HandleSocket;
                cell.OnLockClicked += HandleLock;
                _socketList.Add(cell);
            }

            _coreList.Clear();
            _coreList.AddRange(EquipmentHelper.Inventory(_selected));
            _coreEmpty.SetActive(_coreList.Count == 0);
            if (_coreScrollReady == false)
            {
                _coreScrollReady = true;
                _coreScroll.Initialize(this);
                return;
            }
            _coreScroll.Reload();
        }

        int IRecyclableScrollDataSource.GetItemCount()
        {
            return _coreList.Count;
        }

        void IRecyclableScrollDataSource.CreateCell(IRecyclableItem cell, int index)
        {
            var core = cell as CoreCellComponent;
            if (core == null || index < 0 || index >= _coreList.Count)
            {
                return;
            }
            core.SetData(_coreList[index]);
            core.OnClicked -= HandleCore;
            core.OnClicked += HandleCore;
            core.OnLockClicked -= HandleLock;
            core.OnLockClicked += HandleLock;
        }

        private void HandleSocket(int coreId)
        {
            if (coreId > 0)
            {
                _listener?.OnClickSocketCore(coreId);
            }
        }

        private void HandleCore(int coreId)
        {
            _listener?.OnClickInventoryCore(_selected, coreId);
        }

        private void HandleLock(int coreId)
        {
            if (coreId > 0)
            {
                _listener?.OnClickCoreLock(coreId);
            }
        }

        private void ReleaseAll()
        {
            for(int i = 0; i < _socketList.Count; ++i)
            {
                CoreCellComponent.Auto.Release(_socketList[i]);
            }
            _socketList.Clear();
        }
    }
}
