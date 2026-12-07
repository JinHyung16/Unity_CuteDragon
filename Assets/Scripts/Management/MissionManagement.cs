using System.Collections.Generic;
using Game.Core;
using Game.System;
using Game.UIFramework;
using UnityEngine;

namespace Game.UI
{
    public class MissionManagement
        : GameBaseManagement
        , MissionWindow.IListener
        , MonsterCollectionWindow.IListener
    {
        private readonly List<RewardGrant> _grantedList = new List<RewardGrant>(4);

        private readonly List<RewardIconEntry> _rewardList = new List<RewardIconEntry>(4);

        private readonly List<RewardIconEntry> _boxRewardList = new List<RewardIconEntry>(4);

        public void OpenMissionWindow()
        {
            if (SystemUnlockHelper.IsUnlocked(SystemUnlockType.Mission) == false)
            {
                ShowLockedToast(SystemUnlockType.Mission);
                return;
            }
            GetWindow(MissionWindow.Key).Open(this);
        }

        public void ClickMissionPanel(MissionPanelEntry entry)
        {
            if (entry.IsHint || entry.State != MissionStateType.Ready)
            {
                Get<LobbyManagement>()?.OpenLobbyContent(entry.Menu);
                return;
            }
            _grantedList.Clear();
            if (GameManager.Instance.MissionMgr.Claim(GameRoot.Instance.MissionDataContainer.Get(entry.Id), _grantedList))
            {
                Granted();
            }
        }

        public void OpenMonsterCollectionWindow()
        {
            if (SystemUnlockHelper.IsUnlocked(SystemUnlockType.MonsterCollection) == false)
            {
                ShowLockedToast(SystemUnlockType.MonsterCollection);
                return;
            }
            GetWindow(MonsterCollectionWindow.Key).Open(this);
        }

        protected override void AddWindows()
        {
            base.AddWindows();
            RegisterWindow(MissionWindow.Key, WindowType.Popup);
            RegisterWindow(RewardBubblePopup.Key, WindowType.GlobalPopup);
            RegisterWindow(MonsterCollectionWindow.Key, WindowType.Popup);
        }

        void MissionWindow.IListener.OnClickMissionBox(MissionBoxEntry entry, RectTransform chest)
        {
            if (entry.State != MissionStateType.Ready)
            {
                MissionHelper.BuildBoxRewards(entry.Id, _boxRewardList);
                GetWindow(RewardBubblePopup.Key).Open(TooltipPopup.ScreenPointOf(chest), _boxRewardList);
                return;
            }
            _grantedList.Clear();
            if (GameManager.Instance.MissionMgr.ClaimPointsIn(GameRoot.Instance.MissionPointRewardDataContainer.Get(entry.Id).MissionCategoryType, _grantedList))
            {
                Granted();
            }
        }

        void MissionWindow.IListener.OnClickAttendance()
        {
            _grantedList.Clear();
            if (GameManager.Instance.MissionMgr.ClaimAttendance(_grantedList))
            {
                Granted();
            }
        }

        void MissionWindow.IListener.OnClickMissionRow(MissionRowEntry entry)
        {
            if (entry.State == MissionStateType.GoTo)
            {
                CloseWindow(MissionWindow.Key);
                Get<LobbyManagement>()?.OpenLobbyContent(MissionHelper.GoToMenu(entry.Id));
                return;
            }
            _grantedList.Clear();
            if (GameManager.Instance.MissionMgr.ClaimMissionsIn(GameRoot.Instance.MissionDataContainer.Get(entry.Id).MissionCategoryType, _grantedList))
            {
                Granted();
            }
        }

        void MonsterCollectionWindow.IListener.OnClickClaimMonster(int id)
        {
            ClaimAllMonsters();
        }

        void MonsterCollectionWindow.IListener.OnClickClaimTab(MonsterCollectionTabType tabType)
        {
            ClaimAllMonsters();
        }

        private void ClaimAllMonsters()
        {
            _grantedList.Clear();
            var collection = GameManager.Instance.MonsterCollectionMgr;
            var rows = GameRoot.Instance.MonsterCollectionDataContainer.AllValueList;
            var claimed = false;
            for(int i = 0; i < rows.Count; ++i)
            {
                if (collection.Claim(rows[i]))
                {
                    _grantedList.Add(new RewardGrant { Currency = CurrencyType.Diamond, Amount = rows[i].RewardDiamond });
                    claimed = true;
                }
            }
            for(int i = 0; i < rows.Count; ++i)
            {
                claimed |= collection.ClaimTab(rows[i].MonsterCollectionTabType, _grantedList);
            }
            if (claimed)
            {
                Granted();
            }
        }

        private void Granted()
        {
            _rewardList.Clear();
            MergeGrants();
            RewardHelper.AddGrants(_grantedList, _rewardList);
            Refreshed();
            Get<LobbyManagement>()?.ShowRewards(_rewardList, Localization.GetString(LocalKey.Mission_RewardTitle));
        }

        private void MergeGrants()
        {
            for(int i = _grantedList.Count - 1; i > 0; --i)
            {
                var grant = _grantedList[i];
                for(int j = 0; j < i; ++j)
                {
                    var kept = _grantedList[j];
                    if (kept.Currency == grant.Currency && kept.Skill == grant.Skill)
                    {
                        kept.Amount += grant.Amount;
                        _grantedList[j] = kept;
                        _grantedList.RemoveAt(i);
                        break;
                    }
                }
            }
        }

        private void Refreshed()
        {
            GameEvents.RaiseCurrencyChanged();
            var mission = GetWindow(MissionWindow.Key, false);
            if (mission != null && mission.IsOpen())
            {
                mission.Refresh();
            }
            var collection = GetWindow(MonsterCollectionWindow.Key, false);
            if (collection != null && collection.IsOpen())
            {
                collection.Refresh();
            }
        }
    }
}
