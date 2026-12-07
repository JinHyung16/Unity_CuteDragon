using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using Game.System;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    public class ElpisWindow : BaseWindow, IWindowUpdate
        , ICurrencyBarOwner
        , ILobbyMenuWindow
        , IRecyclableScrollDataSource
        , ILanguageRefresh
    {
        public static readonly WindowKey<ElpisWindow> Key = new WindowKey<ElpisWindow>("UI/Windows/ElpisWindow");

        private struct ElpisRosterEntry
        {
            public int Id;
            public bool Owned;
            public double CombatPower;
        }

        public interface IListener
        {
            void OnClickLocked(SystemUnlockType unlockType);
            void OnClickCard(int id);
            void OnClickRecruit();
            void OnClickFormation(int slot);
            void OnClickUnequipAt(int slot);
            void OnClickEquipAt(int slot, int id);
        }
        

        [SerializeField] private List<CurrencyType> _currencyTypeList = new List<CurrencyType>();
        
        [SerializeField] private RecyclableGrid _cardScroll;

        [SerializeField] private FormationComponent _formation;
        [SerializeField] private CButton _recruitButton;
        [SerializeField] private TextMeshProUGUI _recruitLabel;
        [SerializeField] private GameObject _recruitLock;
        [SerializeField] private RedDotComponent _recruitRedDot;
        [SerializeField] private RectTransform _dragGhost;
        [SerializeField] private ElpisCardComponent _dragGhostCard;
        [SerializeField] private Vector2 _ghostOffset = new Vector2(0f, 120f);


        private List<ElpisRosterEntry> _rosterList = new List<ElpisRosterEntry>();
        private bool _cardScrollReady;
        private IListener _listener;
        private ElpisCardComponent _pickedCard;
        private int _pickedId;
        private int _hoverSlot = FormationComponent.NoSlot;
        private bool _ghostReturning;
        private float _ghostReturnTime;
        private Vector3 _ghostFrom;

        LobbyMenuType ILobbyMenuWindow.MenuType => LobbyMenuType.Elpis;

        IReadOnlyList<CurrencyType> ICurrencyBarOwner.CurrencyTypeList => _currencyTypeList;

        protected override void Awake()
        {
            base.Awake();

            _formation.OnSlotClicked += slot => _listener?.OnClickFormation(slot);
            _formation.OnSlotRemoved += slot => _listener?.OnClickUnequipAt(slot);
            _recruitButton.onClick.AddListener(() => _listener?.OnClickRecruit());
        }

        void IWindowUpdate.OnUpdate(float deltaTime)
        {
            if (_ghostReturning == false)
            {
                return;
            }
            var t = Mathf.Clamp01((Time.unscaledTime - _ghostReturnTime) / GameRoot.Instance.UITweenStyleDataContainer.Data.ElpisDragReturnSeconds);
            var target = _pickedCard != null ? _pickedCard.transform.position : _ghostFrom;
            _dragGhost.position = Vector3.Lerp(_ghostFrom, target, 1f - (1f - t) * (1f - t));
            if (t >= 1f)
            {
                EndGhost();
            }
        }

        void IWindowUpdate.OnFixedUpdate(float fixedDeltaTime)
        {
        }

        protected override void OnClose()
        {
            EndGhost();
            base.OnClose();
            _listener = null;
        }

        int IRecyclableScrollDataSource.GetItemCount()
        {
            return _rosterList.Count;
        }

        void IRecyclableScrollDataSource.CreateCell(IRecyclableItem cell, int index)
        {
            var card = cell as ElpisCardComponent;
            if (card == null || index < 0 || index >= _rosterList.Count)
            {
                return;
            }
            ApplyCard(card, _rosterList[index]);
            card.OnClicked -= HandleCardClicked;
            card.OnClicked += HandleCardClicked;
            card.OnPickBegin -= HandlePickBegin;
            card.OnPickBegin += HandlePickBegin;
            card.OnPickMove -= HandlePickMove;
            card.OnPickMove += HandlePickMove;
            card.OnPickEnd -= HandlePickEnd;
            card.OnPickEnd += HandlePickEnd;
        }

        private Camera CanvasCamera()
        {
            var canvas = GetComponentInParent<Canvas>();
            return canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        }

        private void MoveGhost(Vector2 screenPoint)
        {
            RectTransformUtility.ScreenPointToWorldPointInRectangle((RectTransform)_dragGhost.parent, screenPoint + _ghostOffset, CanvasCamera(), out var world);
            _dragGhost.position = world;
        }

        private void HandlePickBegin(ElpisCardComponent card, Vector2 screenPoint)
        {
            if (_ghostReturning)
            {
                EndGhost();
            }
            _pickedCard = card;
            _pickedId = card.Id;
            for(int i = 0; i < _rosterList.Count; ++i)
            {
                if (_rosterList[i].Id == card.Id)
                {
                    ApplyCard(_dragGhostCard, _rosterList[i]);
                    break;
                }
            }
            _dragGhost.sizeDelta = ((RectTransform)card.transform).rect.size;
            _dragGhost.localScale = Vector3.one * GameRoot.Instance.UITweenStyleDataContainer.Data.ElpisDragPickScale;
            _dragGhost.gameObject.SetActive(true);
            MoveGhost(screenPoint);
            _hoverSlot = FormationComponent.NoSlot;
            _formation.SetDropTarget(true, _hoverSlot);
        }

        private void HandlePickMove(ElpisCardComponent card, Vector2 screenPoint)
        {
            if (card != _pickedCard || _ghostReturning)
            {
                return;
            }
            MoveGhost(screenPoint);
            var slot = _formation.SlotAt(screenPoint, CanvasCamera());
            if (slot != _hoverSlot)
            {
                _hoverSlot = slot;
                _formation.SetDropTarget(true, slot);
            }
        }

        private void HandlePickEnd(ElpisCardComponent card, Vector2 screenPoint)
        {
            if (card != _pickedCard)
            {
                return;
            }
            var slot = _formation.SlotAt(screenPoint, CanvasCamera());
            _formation.SetDropTarget(false, FormationComponent.NoSlot);
            _hoverSlot = FormationComponent.NoSlot;
            if (slot == FormationComponent.NoSlot)
            {
                _ghostFrom = _dragGhost.position;
                _ghostReturnTime = Time.unscaledTime;
                _ghostReturning = true;
                return;
            }
            EndGhost();
            DropOn(slot, _pickedId);
        }

        private void EndGhost()
        {
            _ghostReturning = false;
            _pickedCard = null;
            _dragGhost.gameObject.SetActive(false);
        }

        private void DropOn(int slot, int id)
        {
            if (slot != FormationComponent.MainSlot && GameManager.Instance.ElpisMgr.SquadOpen == false)
            {
                _listener?.OnClickLocked(SystemUnlockType.Formation);
                return;
            }
            _listener?.OnClickEquipAt(slot, id);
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
            _formation.Refresh(0);
            RefreshRecruit();
            RefreshElpis();
        }

        public void RefreshCurrency()
        {
            _cardScroll.RefreshVisibleCells();
        }

        private void RefreshRecruit()
        {
            _recruitLabel.SetText(ShopGacha.DataOf(ShopGachaType.Elpis).Name);
            _recruitLock.SetActive(SystemUnlockHelper.IsLockShown(SystemUnlockType.ElpisRecruit));
            _recruitRedDot.SetVisible(NoticeHelper.ElpisRecruit());
        }

        public int Neighbor(int id, int direction)
        {
            for(int i = 0; i < _rosterList.Count; ++i)
            {
                if (_rosterList[i].Id == id)
                {
                    return _rosterList[(i + direction + _rosterList.Count) % _rosterList.Count].Id;
                }
            }
            return id;
        }

        private void RefreshElpis()
        {
            var elpisDataList = ElpisHelper.GetElpisDataList();
            if (elpisDataList == null)
            {
                return;
            }

            var entries = new List<ElpisRosterEntry>(elpisDataList.Count);
            for(int i = 0; i < elpisDataList.Count; ++i)
            {
                var elpis = elpisDataList[i];
                entries.Add(new ElpisRosterEntry
                {
                    Id = elpis.Id,
                    Owned = ElpisHelper.IsOwned(elpis.Id),
                    CombatPower = GameManager.Instance.StatMgr.CombatPowerOf(elpis),
                });
            }

            entries.Sort(CompareEntry);
            SetRoster(entries);
        }

        public RectTransform FormationRect(int slot)
        {
            return _formation.SlotRect(slot);
        }

        private void SetRoster(IReadOnlyList<ElpisRosterEntry> entries)
        {
            _rosterList.Clear();
            if (entries != null)
            {
                for(int i = 0; i < entries.Count; ++i)
                {
                    _rosterList.Add(entries[i]);
                }
            }

            if (_cardScrollReady == false)
            {
                _cardScrollReady = true;
                _cardScroll.Initialize(this);
                return;
            }
            _cardScroll.Reload();
        }

        private static int CompareEntry(ElpisRosterEntry a, ElpisRosterEntry b)
        {
            if (a.Owned != b.Owned)
            {
                return a.Owned ? -1 : 1;
            }
            var elpisManager = GameManager.Instance.ElpisMgr;
            var pendingA = elpisManager.IsPending(a.Id);
            if (pendingA != elpisManager.IsPending(b.Id))
            {
                return pendingA ? -1 : 1;
            }
            var key = b.CombatPower.CompareTo(a.CombatPower);
            return key != 0 ? key : a.Id.CompareTo(b.Id);
        }

        private void ApplyCard(ElpisCardComponent card, ElpisRosterEntry entry)
        {
            var elpisMgr = GameManager.Instance.ElpisMgr;
            card.SetData(entry.Id);
            card.SetLocked(entry.Owned == false);
            card.SetPickable(entry.Owned);
            card.SetRedDot(NoticeHelper.Elpis(entry.Id));
            card.SetName(entry.Owned ? Localization.GetString(LocalKey.Public_Level, ElpisHelper.GetLevel(entry.Id)) : string.Empty);
            card.SetStars(ElpisHelper.GetStars(entry.Id), ElpisHelper.GetMaxStars());
            card.SetEquipped(InSquad(elpisMgr, entry.Id));
        }

        private static bool InSquad(ElpisManager elpisMgr, int id)
        {
            return id == elpisMgr.EquippedId || (elpisMgr.SquadOpen && (id == elpisMgr.SubAt(0) || id == elpisMgr.SubAt(1)));
        }

        public RectTransform RecruitRect => (RectTransform)_recruitButton.transform;

        public RectTransform CardRect(int elpisId)
        {
            foreach (var card in GetComponentsInChildren<ElpisCardComponent>())
            {
                if (card.Id == elpisId)
                {
                    return (RectTransform)card.transform;
                }
            }
            return null;
        }

        private void HandleCardClicked(int id)
        {
            _listener?.OnClickCard(id);
        }
    }
}
