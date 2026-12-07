using Game.Core;
using Game.UIFramework;

namespace Game.UI
{
    public class DungeonManagement
        : GameBaseManagement
        , DungeonChallengePopup.IListener
        , DungeonWeekdayPopup.IListener
    {
        public void OpenEntry(DungeonType dungeonType)
        {
            if (dungeonType != DungeonType.Element && dungeonType != DungeonType.Equipment)
            {
                OpenStagePopup(dungeonType);
                return;
            }
            var weekday = GetWindow(DungeonWeekdayPopup.Key);
            if (weekday.IsOpen())
            {
                weekday.Close();
            }
            weekday.Open(this, dungeonType);
        }

        void DungeonWeekdayPopup.IListener.OnClickDay(DungeonType dungeonType, WeekdayType weekday)
        {
            if (weekday != Game.System.DungeonManager.Today())
            {
                ShowToast(Localization.GetString(LocalKey.Dungeon_OpensOnToast, Localization.GetString(DungeonChallengePopup.WeekdayKey(weekday))), ColorType.Amber);
                return;
            }
            CloseWindow(DungeonWeekdayPopup.Key);
            OpenStagePopup(dungeonType);
        }

        public void OpenStagePopup(DungeonType dungeonType)
        {
            if (Game.Combat.DungeonChallenge.IsChallengeType(dungeonType) == false)
            {
                return;
            }
            var challenge = GetWindow(DungeonChallengePopup.Key);
            if (challenge.IsOpen())
            {
                challenge.Close();
            }
            challenge.Open(this, dungeonType);
        }

        public bool EnterChallenge(DungeonType dungeonType, ElementType element, EquipmentPartType partA, EquipmentPartType partB)
        {
            if (Ready() == false)
            {
                return false;
            }
            var gm = GameManager.Instance;
            if (gm.DungeonMgr.TryEnterChallenge(dungeonType, element, partA, partB) == false)
            {
                ShowToast(Localization.GetString(LocalKey.Toast_NotEnoughCurrency, DungeonHelper.BookmarkName(dungeonType)), ColorType.Amber);
                return false;
            }
            gm.CombatMgr.EnterChallengeRun(element, partA, partB);
            Get<CombatManagement>()?.EnterCombat();
            return true;
        }

        public void CloseAll()
        {
            CloseWindow(DungeonChallengePopup.Key);
            CloseWindow(DungeonWeekdayPopup.Key);
        }

        protected override void AddWindows()
        {
            base.AddWindows();
            RegisterWindow(DungeonChallengePopup.Key, WindowType.Popup);
            RegisterWindow(DungeonWeekdayPopup.Key, WindowType.Popup);
        }

        void DungeonChallengePopup.IListener.OnClickChallengeEnter(DungeonType dungeonType, ElementType element, EquipmentPartType partA, EquipmentPartType partB)
        {
            if (EnterChallenge(dungeonType, element, partA, partB))
            {
                CloseWindow(DungeonChallengePopup.Key);
            }
        }

        void DungeonChallengePopup.IListener.OnClickChallengeSweep(DungeonType dungeonType, ElementType element, EquipmentPartType partA, EquipmentPartType partB)
        {
            if (SweepChallenge(dungeonType, element, partA, partB))
            {
                CloseWindow(DungeonChallengePopup.Key);
            }
        }

        void DungeonChallengePopup.IListener.OnClickChallengeBookmark(DungeonType dungeonType)
        {
            if (Ready() == false)
            {
                return;
            }
            if (GameManager.Instance.DungeonMgr.TryBuyBookmark(dungeonType) == false)
            {
                ShowToast(CurrencyHelper.GetNotEnoughMessage(CurrencyType.Diamond), ColorType.Amber);
                return;
            }
            GameEvents.RaiseCurrencyChanged();
            Refresh();
        }

        public bool SweepChallenge(DungeonType dungeonType, ElementType element, EquipmentPartType partA, EquipmentPartType partB)
        {
            if (Ready() == false)
            {
                return false;
            }
            var dungeon = GameManager.Instance.DungeonMgr;
            if (dungeon.HasRecord(dungeonType, element) == false)
            {
                return false;
            }
            var result = dungeon.Sweep(dungeonType, element, partA, partB);
            if (result == null)
            {
                ShowToast(Localization.GetString(LocalKey.Toast_NotEnoughCurrency, DungeonHelper.BookmarkName(dungeonType)), ColorType.Amber);
                return false;
            }
            GameEvents.RaiseCurrencyChanged();
            GameManager.Instance.CombatMgr.ShowSweepResult(result);
            Get<ResultManagement>()?.OpenResult();
            Refresh();
            return true;
        }

        private bool Ready()
        {
            return GameManager.Instance.IsBootstrapped;
        }

        private void Refresh()
        {
            var challenge = GetWindow(DungeonChallengePopup.Key, false);
            if (challenge != null && challenge.IsOpen())
            {
                challenge.Refresh();
            }
            Get<LobbyManagement>()?.RefreshDungeonWindow();
        }
    }
}
