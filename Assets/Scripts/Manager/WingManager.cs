using System;
using Game.Core;
using Game.DataLoader;

namespace Game.System
{
    public class WingManager : BaseManager
    {
        private int _stagePaid;

        private static SaveData Save => GameManager.Instance.SaveMgr.Data;

        public int AccountLevel => Save.AccountLevel;

        public int AccountExperience => Save.AccountExperience;

        public int NextExperience
        {
            get
            {
                var accountConfigData = GameRoot.Instance.AccountConfigDataContainer.Data;
                return accountConfigData.AccountLevelExperienceBase + accountConfigData.AccountLevelExperienceStep * Save.AccountLevel;
            }
        }

        public int Max
        {
            get
            {
                var wingConfigData = GameRoot.Instance.WingConfigDataContainer.Data;
                return Math.Min(wingConfigData.WingMaxCap, wingConfigData.WingStartMax + wingConfigData.WingMaxPerLevel * (Save.AccountLevel - 1));
            }
        }

        public int Wings
        {
            get
            {
                Refresh();
                return Save.Wings;
            }
        }

        public bool CanWatchAd
        {
            get
            {
                var wingConfigData = GameRoot.Instance.WingConfigDataContainer.Data;
                Refresh();
                return Save.AdWingCount < wingConfigData.AdWingDailyCount;
            }
        }

        public int AdLeft
        {
            get
            {
                var wingConfigData = GameRoot.Instance.WingConfigDataContainer.Data;
                Refresh();
                return Math.Max(0, wingConfigData.AdWingDailyCount - Save.AdWingCount);
            }
        }

        public int DiamondLeft
        {
            get
            {
                var wingConfigData = GameRoot.Instance.WingConfigDataContainer.Data;
                Refresh();
                return Math.Max(0, wingConfigData.DiamondWingDailyCount - Save.DiamondWingCount);
            }
        }

        public bool TryBuyWithDiamond()
        {
            var wingConfigData = GameRoot.Instance.WingConfigDataContainer.Data;
            if (DiamondLeft <= 0 || GameManager.Instance.EconomyMgr.TrySpendDiamond(wingConfigData.DiamondWingCost) == false)
            {
                return false;
            }
            Save.DiamondWingCount++;
            Add(wingConfigData.DiamondWingAmount);
            return true;
        }

        public TimeSpan NextRegen()
        {
            var wingConfigData = GameRoot.Instance.WingConfigDataContainer.Data;
            Refresh();
            if (Save.Wings >= Max)
            {
                return TimeSpan.Zero;
            }
            var next = Save.WingRegenUtcTicks + TimeSpan.FromSeconds(wingConfigData.WingRegenSeconds).Ticks;
            return TimeSpan.FromTicks(Math.Max(0L, next - DateTime.UtcNow.Ticks));
        }

        public void Add(int amount)
        {
            var wingConfigData = GameRoot.Instance.WingConfigDataContainer.Data;
            if (amount <= 0)
            {
                return;
            }
            Refresh();
            Save.Wings = Math.Min(wingConfigData.WingOverflowCap, Save.Wings + amount);
            Commit();
        }

        public bool TryPayStage(int stageNumber)
        {
            var cost = GameRoot.Instance.ZoneDataContainer.GetByStage(stageNumber).WingCost;
            if (TrySpend(cost) == false)
            {
                return false;
            }
            _stagePaid = cost;
            return true;
        }

        public bool TryWatchAd()
        {
            var wingConfigData = GameRoot.Instance.WingConfigDataContainer.Data;
            if (CanWatchAd == false)
            {
                return false;
            }
            Save.AdWingCount++;
            Add(wingConfigData.AdWingAmount);
            return true;
        }

        public void SettleStage(bool win)
        {
            var accountConfigData = GameRoot.Instance.AccountConfigDataContainer.Data;
            var wingConfigData = GameRoot.Instance.WingConfigDataContainer.Data;
            var used = win ? _stagePaid : Math.Min(_stagePaid, wingConfigData.WingLossCost);
            var refund = _stagePaid - used;
            _stagePaid = 0;
            if (refund > 0)
            {
                Save.Wings = Math.Min(wingConfigData.WingOverflowCap, Save.Wings + refund);
            }
            GainExperience(used * accountConfigData.AccountExperiencePerWing);
        }

        public void SettleDungeon()
        {
            var accountConfigData = GameRoot.Instance.AccountConfigDataContainer.Data;
            GainExperience(accountConfigData.DungeonAccountExperience);
        }

        protected override void OnInitialize()
        {
            EnsureDefaults();
            GameEvents.OnSaveLoaded += HandleSaveLoaded;
        }

        protected override void OnDispose()
        {
            GameEvents.OnSaveLoaded -= HandleSaveLoaded;
        }

        private void HandleSaveLoaded()
        {
            EnsureDefaults();
        }

        private void EnsureDefaults()
        {
            var save = Save;
            if (save == null || save.AccountLevel > 0)
            {
                return;
            }
            save.AccountLevel = 1;
            save.AccountExperience = 0;
            save.Wings = Max;
            save.WingRegenUtcTicks = DateTime.UtcNow.Ticks;
        }

        public bool TrySpend(int amount)
        {
            Refresh();
            if (amount < 0 || Save.Wings < amount)
            {
                return false;
            }
            var wasFull = Save.Wings >= Max;
            Save.Wings -= amount;
            if (wasFull && Save.Wings < Max)
            {
                Save.WingRegenUtcTicks = DateTime.UtcNow.Ticks;
            }
            Commit();
            return true;
        }

        private void GainExperience(int amount)
        {
            var save = Save;
            save.AccountExperience += Math.Max(0, amount);
            var leveled = false;
            while (save.AccountExperience >= NextExperience)
            {
                save.AccountExperience -= NextExperience;
                save.AccountLevel++;
                leveled = true;
            }
            if (leveled && save.Wings < Max)
            {
                save.Wings = Max;
                save.WingRegenUtcTicks = DateTime.UtcNow.Ticks;
            }
            Commit();
        }

        private void Refresh()
        {
            var wingConfigData = GameRoot.Instance.WingConfigDataContainer.Data;
            var save = Save;
            var now = DateTime.UtcNow.Ticks;
            if (DailyReset.IsExpired(save.WingDailyResetUtcTicks))
            {
                save.WingDailyResetUtcTicks = DailyReset.PeriodStartTicks();
                save.AdWingCount = 0;
                save.DiamondWingCount = 0;
                save.Wings = Math.Min(wingConfigData.WingOverflowCap, save.Wings + wingConfigData.WingDailyFree);
            }

            var max = Max;
            if (save.Wings >= max)
            {
                save.WingRegenUtcTicks = now;
                return;
            }
            var step = TimeSpan.FromSeconds(wingConfigData.WingRegenSeconds).Ticks;
            if (step <= 0L || now < save.WingRegenUtcTicks)
            {
                save.WingRegenUtcTicks = now;
                return;
            }
            var gained = (int)Math.Min(max - save.Wings, (now - save.WingRegenUtcTicks) / step);
            if (gained <= 0)
            {
                return;
            }
            save.Wings += gained;
            save.WingRegenUtcTicks = save.Wings >= max ? now : save.WingRegenUtcTicks + gained * step;
        }

        private static void Commit()
        {
            GameManager.Instance.SaveMgr.Save();
            GameEvents.RaiseCurrencyChanged();
        }
    }
}
