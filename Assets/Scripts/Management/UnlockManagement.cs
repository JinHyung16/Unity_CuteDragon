using Game.DataLoader;
using System.Collections.Generic;
using Game.Core;
using Game.UIFramework;
using Game.Utility;
using UnityEngine;

namespace Game.UI
{
    public class UnlockManagement : GameBaseManagement
    {
        private bool _pending;

        private bool _reserved;

        private bool _busy;

        private int _remaining;

        private List<SystemUnlockType> _openedList = new List<SystemUnlockType>();

        private List<GameObject> _lockList = new List<GameObject>();

        private List<RectTransform> _appearList = new List<RectTransform>();

        private List<UnlockRevealEntry> _revealList = new List<UnlockRevealEntry>();

        public bool IsBusy => _busy || _reserved;

        protected override void OnInitialize()
        {
            _windowManagement.OnWindowOpened += HandleWindowOpened;
            _windowManagement.OnAllPopupsClosed += HandleAllPopupsClosed;
            GameManager.Instance.UnlockMgr.OnNewChanged += HandleNewChanged;
        }

        protected override void OnDispose()
        {
            GameManager.Instance.UnlockMgr.OnNewChanged -= HandleNewChanged;
            if (WindowManagement.IsValidInstance)
            {
                _windowManagement.OnWindowOpened -= HandleWindowOpened;
                _windowManagement.OnAllPopupsClosed -= HandleAllPopupsClosed;
            }
        }

        protected override void AddWindows()
        {
            base.AddWindows();
            RegisterWindow(UnlockRevealPopup.Key, WindowType.Popup);
        }

        public void RunAgain()
        {
            _pending = true;
            TryRun();
        }

        public void TryRun()
        {
            if (_pending == false || _busy)
            {
                return;
            }
            var lobby = GetWindow(LobbyWindow.Key, false);
            if (lobby == null || lobby.IsOpen() == false)
            {
                _reserved = false;
                return;
            }
            if (IsAnyPopupOpen() || Get<CombatManagement>().InCombat)
            {
                return;
            }
            if (Get<LobbyManagement>().HasQueued)
            {
                Tween.Delay(0f, TryRun);
                return;
            }

            _pending = false;
            _reserved = false;
            var unlock = GameManager.Instance.UnlockMgr;
            _openedList.Clear();
            _openedList.AddRange(unlock.CollectOpened());
            if (_openedList.Count == 0)
            {
                if (unlock.IsLegacy)
                {
                    unlock.EndLegacy();
                }
                return;
            }

            _busy = true;
            if (unlock.IsLegacy)
            {
                for(int i = 0; i < _openedList.Count; ++i)
                {
                    unlock.Reveal(_openedList[i], true);
                }
                unlock.EndLegacy();
                Finish();
                return;
            }

            _revealList.Clear();
            _revealList.AddRange(SystemUnlockHelper.BuildReveals(_openedList, GetWindow(LobbyWindow.Key, false), GetWindow(LobbyMenuWindow.Key, false)));
            ShowReveals();
        }

        private void ShowReveals()
        {
            if (_revealList.Count == 0)
            {
                Reveal();
                return;
            }
            GetWindow(UnlockRevealPopup.Key).Open(_revealList, Reveal);
        }

        private void Reveal()
        {
            var unlock = GameManager.Instance.UnlockMgr;
            var lobby = GetWindow(LobbyWindow.Key, false);
            var menu = GetWindow(LobbyMenuWindow.Key, false);
            var style = GameRoot.Instance.UnlockStyleDataContainer.Data;
            var slot = 0;
            _remaining = 0;

            for(int i = 0; i < _openedList.Count; ++i)
            {
                var unlockType = _openedList[i];
                unlock.Reveal(unlockType, false);
                if (unlockType == SystemUnlockType.Skill)
                {
                    continue;
                }

                var siteType = GameRoot.Instance.SystemUnlockDataContainer.GetByType(unlockType).BadgeUnlockType;
                if (siteType != unlockType)
                {
                    var site = lobby.GetRevealSite(siteType) ?? menu.GetRevealSite(siteType);
                    if (site == null)
                    {
                        unlock.MarkNew(unlockType);
                        continue;
                    }
                    var roundSite = lobby.IsRoundSite(siteType);
                    Schedule(slot++, style, () => PlayGlow(site, roundSite, unlockType));
                    continue;
                }

                _lockList.Clear();
                lobby.CollectRevealLocks(unlockType, _lockList);
                menu.CollectRevealLocks(unlockType, _lockList);
                _appearList.Clear();
                lobby.CollectRevealAppears(unlockType, _appearList);
                if (_lockList.Count == 0 && _appearList.Count == 0)
                {
                    unlock.MarkNew(unlockType);
                    continue;
                }
                for(int k = 0; k < _appearList.Count; ++k)
                {
                    var target = _appearList[k];
                    Schedule(slot++, style, () => PlayAppear(target, unlockType));
                }
                var roundLock = lobby.IsRoundSite(unlockType);
                for(int k = 0; k < _lockList.Count; ++k)
                {
                    var target = _lockList[k];
                    Schedule(slot++, style, () => PlayBreak(target, roundLock, unlockType));
                }
            }

            if (_remaining == 0)
            {
                Complete();
            }
        }

        private void Schedule(int slot, UnlockStyleData style, global::System.Action play)
        {
            _remaining++;
            Tween.Delay(slot * style.StaggerSeconds, play);
        }

        private void PlayBreak(GameObject lockObject, bool round, SystemUnlockType unlockType)
        {
            var fx = UnlockRevealFxComponent.Auto.CreateForUI(lockObject.transform.parent);
            fx.RectTransform.SetAsLastSibling();
            fx.PlayBreak(lockObject, round, () => HandleRevealed(unlockType));
        }

        private void PlayAppear(RectTransform target, SystemUnlockType unlockType)
        {
            target.gameObject.SetActive(true);
            var fx = UnlockRevealFxComponent.Auto.CreateForUI(target);
            fx.RectTransform.SetAsLastSibling();
            fx.PlayAppear(() => HandleRevealed(unlockType));
        }

        private void PlayGlow(RectTransform site, bool round, SystemUnlockType unlockType)
        {
            var fx = UnlockRevealFxComponent.Auto.CreateForUI(site);
            fx.RectTransform.SetAsLastSibling();
            fx.PlayGlow(true, round, () => HandleRevealed(unlockType));
        }

        private void HandleRevealed(SystemUnlockType unlockType)
        {
            GameManager.Instance.UnlockMgr.MarkNew(unlockType);
            _remaining--;
            if (_remaining > 0)
            {
                return;
            }
            var lobby = GetWindow(LobbyWindow.Key, false);
            Tween.Delay(GameRoot.Instance.UnlockStyleDataContainer.Data.SettleSeconds, Complete);
        }

        private void Complete()
        {
            Finish();
        }

        private void Finish()
        {
            _busy = false;
            _openedList.Clear();
            RefreshSites();
            Get<LobbyManagement>()?.ShowLobbyQueue();
        }

        public void RefreshSites()
        {
            var lobby = GetWindow(LobbyWindow.Key, false);
            if (lobby != null && lobby.IsOpen())
            {
                lobby.Refresh();
            }
            var menu = GetWindow(LobbyMenuWindow.Key, false);
            if (menu != null && menu.IsOpen())
            {
                menu.RefreshStates();
            }
            RefreshBadges();
        }

        private void RefreshBadges()
        {
            var lobby = GetWindow(LobbyWindow.Key, false);
            if (lobby != null && lobby.IsOpen())
            {
                lobby.RefreshNotices();
            }
            var menu = GetWindow(LobbyMenuWindow.Key, false);
            if (menu != null && menu.IsOpen())
            {
                menu.RefreshNotices();
            }
        }

        private void HandleWindowOpened(BaseWindow window)
        {
            var siteType = SiteOf(window);
            if (siteType != SystemUnlockType.None)
            {
                GameManager.Instance.UnlockMgr.MarkSeenAt(siteType);
            }
            if (window is LobbyWindow)
            {
                var unlock = GameManager.Instance.UnlockMgr;
                _pending = true;
                _reserved = unlock.IsLegacy || unlock.CollectOpened().Count > 0;
                Tween.Delay(0f, TryRun);
            }
        }

        private void HandleAllPopupsClosed()
        {
            TryRun();
        }

        private void HandleNewChanged()
        {
            RefreshBadges();
        }

        private static SystemUnlockType SiteOf(BaseWindow window)
        {
            switch (window)
            {
                case DifficultySelectPopup:
                    return SystemUnlockType.DifficultySelect;
                case LobbyWindow:
                    return SystemUnlockType.StageSelect;
                case ElpisWindow:
                    return SystemUnlockType.Elpis;
                case DungeonWindow:
                    return SystemUnlockType.Dungeon;
                case MissionWindow:
                    return SystemUnlockType.Mission;
                case MonsterCollectionWindow:
                    return SystemUnlockType.MonsterCollection;
            }
            if (window is ILobbyMenuWindow content)
            {
                var menu = LobbyMenuHelper.Get(content.MenuType);
                return menu != null ? menu.SystemUnlockType : SystemUnlockType.None;
            }
            return SystemUnlockType.None;
        }
    }
}
