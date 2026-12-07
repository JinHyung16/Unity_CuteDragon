using System;
using System.Collections.Generic;
using UnityEngine;
using Game.Combat;
using Game.UIFramework;
using Game.Core;

namespace Game.UI
{
    public class ResultManagement
        : GameBaseManagement
        , ResultWindow.IListener
    {
        public void OpenResult()
        {
            var window = GetWindow(ResultWindow.Key);
            if (window == null || window.IsOpen())
            {
                return;
            }
            window.Open(this);
        }

        public void ClaimPendingShards()
        {
            if (GameManager.Instance.StageRewardMgr.ClaimRandomShards(out var card, out var shards) == false)
            {
                return;
            }
            var rewards = new List<RewardIconEntry>(1) { RewardHelper.SkillShard(card, shards) };
            Get<LobbyManagement>().ShowRewards(rewards, Localization.GetString(LocalKey.Public_Acquire));
        }

        public void CloseResult()
        {
            CloseWindow(DamageListPopup.Key);
            CloseWindow(RewardTierPopup.Key);
            CloseWindow(ResultWindow.Key);
        }

        protected override void AddWindows()
        {
            base.AddWindows();
            RegisterWindow(ResultWindow.Key, WindowType.Popup);
            RegisterWindow(DamageListPopup.Key, WindowType.Modal);
            RegisterWindow(RewardTierPopup.Key, WindowType.Popup);
        }

        void ResultWindow.IListener.OnResultPanelCreated(ResultPanel panel)
        {
            panel.OnClickPrimary -= HandleClickPrimary;
            panel.OnClickPrimary += HandleClickPrimary;
            panel.OnClickBridge -= HandleClickLobby;
            panel.OnClickBridge += HandleClickLobby;
            panel.OnClickDamage -= HandleClickDamage;
            panel.OnClickDamage += HandleClickDamage;
            panel.OnClickTier -= HandleClickTier;
            panel.OnClickTier += HandleClickTier;
        }

        private void HandleClickDamage()
        {
            GetWindow(DamageListPopup.Key).Open();
        }

        public void ShowDamage(IReadOnlyList<RunDamage> damage)
        {
            GetWindow(DamageListPopup.Key).Open(damage);
        }

        private void HandleClickTier()
        {
            GetWindow(RewardTierPopup.Key).Open();
        }

        private void HandleClickPrimary()
        {
            var gm = GameManager.Instance;
            if (gm.IsBootstrapped == false)
            {
                return;
            }

            var result = gm.CombatMgr.LastResult;
            if (result != null && result.Dungeon != null)
            {
                CloseWindow(ResultWindow.Key);
                Get<LobbyManagement>()?.OpenDungeon(result.Dungeon.DungeonType);
                return;
            }
            if (result != null && result.Cleared)
            {
                gm.DifficultyMgr.SetSelectedStage(result.Stage + 1);
            }
            if (gm.WingMgr.TryPayStage(gm.DifficultyMgr.GetSelectedStage()) == false)
            {
                Get<LobbyManagement>()?.OpenWingShop();
                return;
            }

            gm.CombatMgr.EnterChartSortie();
            CloseWindow(ResultWindow.Key);
            Get<CombatManagement>()?.EnterCombat();
        }

        private void HandleClickLobby()
        {
            CloseWindow(ResultWindow.Key);
            Get<LobbyManagement>()?.OpenLobby();
        }
    }
}
