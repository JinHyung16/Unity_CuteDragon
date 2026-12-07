using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using Game.UIFramework;
using Game.Utility;
using UnityEngine;

namespace Game.UI
{
    public class DungeonWindow : BaseWindow, ICurrencyBarOwner, ILobbyMenuWindow, ILanguageRefresh, IWindowUpdate
    {
        public static readonly WindowKey<DungeonWindow> Key = new WindowKey<DungeonWindow>("UI/Windows/DungeonWindow");

        LobbyMenuType ILobbyMenuWindow.MenuType => LobbyMenuType.Dungeon;

        public interface IListener
        {
            void OnClickDungeon(DungeonType dungeonType);
            void OnClickLockedDungeon(SystemUnlockType unlockType);
        }


        [SerializeField] private List<CurrencyType> _currencyTypeList = new List<CurrencyType>();

        [SerializeField] private RectTransform _slotRoot;

        private IListener _listener;

        private List<DungeonSlotComponent> _slotCompList = new List<DungeonSlotComponent>(4);

        private List<DungeonRewardItem> _rewardList = new List<DungeonRewardItem>(4);

        private int _resetSecond = -1;

        IReadOnlyList<CurrencyType> ICurrencyBarOwner.CurrencyTypeList => _currencyTypeList;

        public RectTransform SlotRect(DungeonType dungeonType)
        {
            for(int i = 0; i < _slotCompList.Count; ++i)
            {
                if (_slotCompList[i].DungeonType == dungeonType)
                {
                    return (RectTransform)_slotCompList[i].transform;
                }
            }
            return null;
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
            ReleaseSlots();

            var rows = DungeonHelper.SortedByOrder();
            if (rows == null)
            {
                return;
            }

            for(int i = 0; i < rows.Count; ++i)
            {
                var row = rows[i];
                var slot = DungeonSlotComponent.Auto.CreateForUI(_slotRoot);
                slot.SetData(row);
                slot.SetStep(DungeonHelper.StepText(row.DungeonType));
                slot.SetTickets(DungeonHelper.Bookmarks(row.DungeonType), DungeonHelper.BookmarkMax());
                slot.SetReset(DungeonHelper.RefillRemaining());
                DungeonHelper.CollectRewards(row.DungeonType, _rewardList);
                slot.SetRewards(_rewardList);
                slot.SetRewardVisible(_rewardList.Count > 0);
                slot.SetLocked(SystemUnlockHelper.IsUnlocked(row.SystemUnlockType) == false,
                    SystemUnlockHelper.Description(row.SystemUnlockType));
                slot.OnClicked += HandleSlotClicked;
                _slotCompList.Add(slot);
            }
        }

        void IWindowUpdate.OnUpdate(float deltaTime)
        {
            var remaining = DungeonHelper.RefillRemaining();
            var second = (int)remaining.TotalSeconds;
            if (second == _resetSecond)
            {
                return;
            }
            _resetSecond = second;
            for(int i = 0; i < _slotCompList.Count; ++i)
            {
                _slotCompList[i].SetReset(remaining);
            }
        }

        void IWindowUpdate.OnFixedUpdate(float fixedDeltaTime)
        {
        }

        protected override void OnClose()
        {
            ReleaseSlots();
            _listener = null;
            base.OnClose();
        }

        private void ReleaseSlots()
        {
            for(int i = 0; i < _slotCompList.Count; ++i)
            {
                _slotCompList[i].Release();
            }
            _slotCompList.Clear();
        }

        private void HandleSlotClicked(DungeonType dungeonType)
        {
            var row = DungeonHelper.Get(dungeonType);
            if (SystemUnlockHelper.IsUnlocked(row.SystemUnlockType) == false)
            {
                _listener?.OnClickLockedDungeon(row.SystemUnlockType);
                return;
            }
            _listener?.OnClickDungeon(dungeonType);
        }
    }
}
