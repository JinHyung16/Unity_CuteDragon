using System.Globalization;
using Game.Core;
using Game.Utility;

namespace Game.UI
{
    public static class IdleRewardHelper
    {
        public static int AdMultiplierValue()
        {
            return (int)GameRoot.Instance.IdleRewardConfigDataContainer.Data.IdleAdMultiplier;
        }

        public static string GoldPerHour()
        {
            return Localization.GetString(LocalKey.IdleReward_PerHour,
                Format.Compact(GameManager.Instance.EconomyMgr.IdleGoldPerSecond() * 3600d));
        }

        public static string TicketPerHour()
        {
            return Localization.GetString(LocalKey.IdleReward_PerHour,
                Number(GameManager.Instance.EquipmentMgr.IdleTicketPerHour));
        }

        public static string CorePerHour()
        {
            return Localization.GetString(LocalKey.IdleReward_PerHour,
                Number(GameRoot.Instance.IdleRewardConfigDataContainer.Data.IdleCorePerHour));
        }

        public static bool EquipmentShown()
        {
            return GameManager.Instance.EquipmentMgr.IsUnlocked;
        }

        public static double PendingGold()
        {
            return global::System.Math.Floor(CurrencyHelper.GetPendingGold());
        }

        public static int PendingTickets()
        {
            return GameManager.Instance.EquipmentMgr.PendingIdleTickets;
        }

        public static int PendingCores()
        {
            return GameManager.Instance.EquipmentMgr.PendingIdleCores;
        }

        public static bool HasPending()
        {
            return PendingGold() >= 1d || PendingTickets() > 0 || PendingCores() > 0;
        }

        public static string MaxHoursText()
        {
            return Localization.GetString(LocalKey.IdleReward_MaxHours,
                GameRoot.Instance.IdleRewardConfigDataContainer.Data.IdleCapSeconds / 3600);
        }

        public static string QuickSweepHours()
        {
            return Localization.GetString(LocalKey.IdleReward_Hours,
                GameRoot.Instance.IdleRewardConfigDataContainer.Data.QuickSweepSeconds / 3600);
        }

        public static double QuickSweepGold()
        {
            return global::System.Math.Floor(GameManager.Instance.EconomyMgr.IdleGoldPerSecond()
                * GameRoot.Instance.IdleRewardConfigDataContainer.Data.QuickSweepSeconds);
        }

        public static string QuickSweepTickets()
        {
            var config = GameRoot.Instance.IdleRewardConfigDataContainer.Data;
            return Number(GameManager.Instance.EquipmentMgr.IdleTicketPerHour * config.QuickSweepSeconds / 3600d);
        }

        public static string QuickSweepCores()
        {
            var config = GameRoot.Instance.IdleRewardConfigDataContainer.Data;
            return Number(config.IdleCorePerHour * config.QuickSweepSeconds / 3600d);
        }

        public static string QuickSweepAdLeft()
        {
            return LeftText(GameManager.Instance.EconomyMgr.QuickSweepAdLeft);
        }

        public static string QuickSweepWingLeft()
        {
            return GameManager.Instance.EconomyMgr.QuickSweepUnlimited
                ? Localization.GetString(LocalKey.IdleReward_QuickSweepUnlimited)
                : LeftText(GameManager.Instance.EconomyMgr.QuickSweepWingLeft);
        }

        public static string QuickSweepAdLabel()
        {
            return Localization.GetString(LocalKey.IdleReward_QuickSweepFree);
        }

        public static string QuickSweepWingCost()
        {
            return Localization.GetString(LocalKey.Public_Count,
                GameRoot.Instance.IdleRewardConfigDataContainer.Data.QuickSweepWingCost);
        }

        public static bool CanQuickSweepAd()
        {
            return GameManager.Instance.EconomyMgr.QuickSweepAdLeft > 0;
        }

        public static bool CanQuickSweepWing()
        {
            var economy = GameManager.Instance.EconomyMgr;
            return economy.QuickSweepUnlimited || (economy.QuickSweepAdLeft <= 0 && economy.QuickSweepWingLeft > 0);
        }

        private static string LeftText(int left)
        {
            return Localization.GetString(LocalKey.IdleReward_LeftCount, left);
        }

        private static string Number(double value)
        {
            return value.ToString("0.##", CultureInfo.InvariantCulture);
        }
    }
}
