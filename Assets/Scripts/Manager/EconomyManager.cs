using System;
using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;

namespace Game.System
{
    public class EconomyManager : BaseManager, IGameUpdate
    {
        private float _accrueSaveTimer;
        private bool _idleAccruing;
        private bool _idleAccruedOnce;

        public double Gold => GameManager.Instance.SaveMgr.Data.Gold;

        public int Diamond => GameManager.Instance.SaveMgr.Data.Diamond;

        public double PendingGold => GameManager.Instance.SaveMgr.Data.PendingGold;

        public void SetIdleAccrual(bool on)
        {
            if (on && _idleAccruing == false && _idleAccruedOnce && CreditIdleGold() > 0)
            {
                Commit();
            }
            _idleAccruing = on;
            if (on)
            {
                _idleAccruedOnce = true;
            }
        }

        public void AddGold(double amount)
        {
            var save = GameManager.Instance.SaveMgr.Data;
            if (amount == 0)
            {
                return;
            }
            save.Gold += amount;
            Commit();
        }

        public bool TrySpendGold(double amount)
        {
            var save = GameManager.Instance.SaveMgr.Data;
            if (amount < 0)
            {
                return false;
            }
            if (save.Gold < amount)
            {
                return false;
            }
            save.Gold -= amount;
            Commit();
            GameManager.Instance.MissionMgr.Record(MissionGoalType.GoldSpend, (long)amount);
            return true;
        }

        public void AddDiamond(int amount)
        {
            var save = GameManager.Instance.SaveMgr.Data;
            if (amount == 0)
            {
                return;
            }
            save.Diamond += amount;
            Commit();
        }

        private void AddRerollTickets(int amount)
        {
            if (amount == 0)
            {
                return;
            }
            GameManager.Instance.SaveMgr.Data.RerollTickets += amount;
            Commit();
        }

        private bool TrySpendRerollTickets(int amount)
        {
            var save = GameManager.Instance.SaveMgr.Data;
            if (amount < 0 || save.RerollTickets < amount)
            {
                return false;
            }
            save.RerollTickets -= amount;
            Commit();
            return true;
        }

        public static CurrencyType StageClawShard(int stage)
        {
            return ClawShardOf(GameRoot.Instance.ZoneDataContainer.GetByStage(stage).EnemyElementType);
        }

        public static CurrencyType ClawShardOf(ElementType elementType)
        {
            switch (elementType)
            {
                case ElementType.Water: return CurrencyType.WaterClawShard;
                case ElementType.Grass: return CurrencyType.GrassClawShard;
                case ElementType.Earth: return CurrencyType.EarthClawShard;
                case ElementType.Lightning: return CurrencyType.LightningClawShard;
                case ElementType.Dark: return CurrencyType.DarkClawShard;
                case ElementType.Light: return CurrencyType.LightClawShard;
                default: return CurrencyType.FireClawShard;
            }
        }

        private static int WalletOf(CurrencyType currencyType)
        {
            return GameManager.Instance.SaveMgr.Data.CurrencyTypeWalletDict.TryGetValue(currencyType, out var amount) ? amount : 0;
        }

        private void AddWallet(CurrencyType currencyType, int amount)
        {
            if (amount == 0)
            {
                return;
            }
            GameManager.Instance.SaveMgr.Data.CurrencyTypeWalletDict[currencyType] = WalletOf(currencyType) + amount;
            Commit();
        }

        private bool TrySpendWallet(CurrencyType currencyType, int amount)
        {
            if (amount < 0 || WalletOf(currencyType) < amount)
            {
                return false;
            }
            GameManager.Instance.SaveMgr.Data.CurrencyTypeWalletDict[currencyType] = WalletOf(currencyType) - amount;
            Commit();
            return true;
        }

        public bool TrySpendDiamond(int amount)
        {
            var save = GameManager.Instance.SaveMgr.Data;
            if (amount < 0 || save.Diamond < amount)
            {
                return false;
            }
            save.Diamond -= amount;
            Commit();
            return true;
        }

        public void Add(CurrencyType currencyType, double amount)
        {
            switch (currencyType)
            {
                case CurrencyType.Gold: AddGold(amount); return;
                case CurrencyType.Diamond: AddDiamond((int)amount); return;
                case CurrencyType.Wing: GameManager.Instance.WingMgr.Add((int)amount); return;
                case CurrencyType.RerollTicket: AddRerollTickets((int)amount); return;
            }
            if (EquipmentManager.IsTicket(currencyType))
            {
                GameManager.Instance.EquipmentMgr.AddTickets(currencyType, (int)amount);
                Commit();
                return;
            }
            AddWallet(currencyType, (int)amount);
        }

        public bool TrySpend(CurrencyType currencyType, double amount)
        {
            switch (currencyType)
            {
                case CurrencyType.Gold: return TrySpendGold(amount);
                case CurrencyType.Diamond: return TrySpendDiamond((int)amount);
                case CurrencyType.RerollTicket: return TrySpendRerollTickets((int)amount);
                default:
                    if (EquipmentManager.IsTicket(currencyType))
                    {
                        if (GameManager.Instance.EquipmentMgr.TrySpendTickets(currencyType, (int)amount) == false)
                        {
                            return false;
                        }
                        Commit();
                        return true;
                    }
                    return TrySpendWallet(currencyType, (int)amount);
            }
        }

        public double Amount(CurrencyType currencyType)
        {
            switch (currencyType)
            {
                case CurrencyType.Gold: return Gold;
                case CurrencyType.Diamond: return Diamond;
                case CurrencyType.Wing: return GameManager.Instance.WingMgr.Wings;
                case CurrencyType.RerollTicket: return GameManager.Instance.SaveMgr.Data.RerollTickets;
                default: return EquipmentManager.IsTicket(currencyType) ? GameManager.Instance.EquipmentMgr.Tickets(currencyType) : WalletOf(currencyType);
            }
        }

        public static double GoldRewardMultiplier()
        {
            var root = GameRoot.Instance;
            var modes = GameManager.Instance.DifficultyMgr;
            var best = 0d;
            for(int mode = 0; mode < modes.DifficultyCount; ++mode)
            {
                var cleared = modes.GetClearedStage(mode);
                if (cleared <= 0)
                {
                    continue;
                }
                var stage = root.StageDataContainer.Get(cleared);
                var gold = stage.StandardGold * root.DifficultyDataContainer.AllValueList[mode].GoldMultiplier
                    * DifficultyManager.EasyGold(mode, stage.StageNumber);
                best = Math.Max(best, gold);
            }
            return Math.Max(1d, best / root.StageRewardConfigDataContainer.Data.RewardGoldReference);
        }

        public static int ScaleGold(CurrencyType currency, int amount)
        {
            if (currency != CurrencyType.Gold)
            {
                return amount;
            }
            var multiplier = GoldRewardMultiplier();
            return multiplier > 1d ? (int)Math.Min(int.MaxValue, Math.Floor(amount * multiplier / 100d) * 100d) : amount;
        }

        public double IdleGoldPerSecond()
        {
            var root = GameRoot.Instance;
            var modes = GameManager.Instance.DifficultyMgr;
            var mode = modes.HighestUnlocked();
            var stage = root.StageDataContainer.Get(Math.Max(1, modes.GetClearedStage(mode)));
            var difficulty = root.DifficultyDataContainer.AllValueList[mode].GoldMultiplier
                * DifficultyManager.EasyGold(mode, stage.StageNumber);
            var perHour = stage.StandardGold * difficulty * root.IdleRewardConfigDataContainer.Data.IdleGoldRatio
                * GameManager.Instance.StatMgr.Compute().GoldGain;
            return perHour / 3600.0;
        }

        public double CreditIdleGold()
        {
            var save = GameManager.Instance.SaveMgr.Data;
            
            var now = NowMs();
            var elapsed = Math.Max(0, (now - save.LastSeen) / 1000.0);
            var capped = Math.Min(elapsed, GameRoot.Instance.IdleRewardConfigDataContainer.Data.IdleCapSeconds);
            var earned = Math.Floor(IdleGoldPerSecond() * capped);
            GameManager.Instance.EquipmentMgr.AccrueIdle(capped);
            if (earned > 0)
            {
                save.PendingGold += earned;
            }

            save.LastSeen = now;
            return earned;
        }

        public double CollectGold()
        {
            var save = GameManager.Instance.SaveMgr.Data;
            
            CreditIdleGold();
            var amount = Math.Floor(save.PendingGold);
            if (amount > 0)
            {
                save.Gold += amount;
                save.PendingGold -= amount;
                Commit();
            }
            return amount;
        }

        public int Collect()
        {
            return ToDisplayInt(CollectGold());
        }

        public bool QuickSweepUnlimited => ShopPurchase.HasUnlimitedQuickSweep();

        public int QuickSweepAdLeft
        {
            get
            {
                var idleRewardConfigData = GameRoot.Instance.IdleRewardConfigDataContainer.Data;
                return Math.Max(0, idleRewardConfigData.QuickSweepAdPerDay - QuickSweepSave().QuickSweepAdCount);
            }
        }

        public int QuickSweepWingLeft
        {
            get
            {
                var idleRewardConfigData = GameRoot.Instance.IdleRewardConfigDataContainer.Data;
                return Math.Max(0, idleRewardConfigData.QuickSweepWingPerDay - QuickSweepSave().QuickSweepWingCount);
            }
        }


        private SaveData QuickSweepSave()
        {
            var save = GameManager.Instance.SaveMgr.Data;
            if (DailyReset.IsExpired(save.QuickSweepResetUtcTicks))
            {
                save.QuickSweepAdCount = 0;
                save.QuickSweepWingCount = 0;
                save.QuickSweepResetUtcTicks = DailyReset.PeriodStartTicks();
            }
            return save;
        }

        public bool TryPayQuickSweepWing()
        {
            var idleRewardConfigData = GameRoot.Instance.IdleRewardConfigDataContainer.Data;
            if (QuickSweepUnlimited)
            {
                return true;
            }
            if (QuickSweepWingLeft <= 0 || GameManager.Instance.WingMgr.TrySpend(idleRewardConfigData.QuickSweepWingCost) == false)
            {
                return false;
            }
            QuickSweepSave().QuickSweepWingCount++;
            return true;
        }

        public bool UseQuickSweepAd()
        {
            if (QuickSweepAdLeft <= 0)
            {
                return false;
            }
            QuickSweepSave().QuickSweepAdCount++;
            return true;
        }

        public double QuickSweep(List<RewardGrant> tickets, List<CoreSave> cores)
        {
            var idleRewardConfigData = GameRoot.Instance.IdleRewardConfigDataContainer.Data;
            var seconds = idleRewardConfigData.QuickSweepSeconds;
            var gold = Math.Floor(IdleGoldPerSecond() * seconds);
            GameManager.Instance.SaveMgr.Data.Gold += gold;
            GameManager.Instance.EquipmentMgr.GrantIdle(seconds, tickets, cores);
            Commit();
            return gold;
        }

        public double ProcessOfflineReward()
        {
            var earned = CreditIdleGold();
            if (earned > 0)
            {
                GameManager.Instance.SaveMgr.Save();
                GameEvents.RaiseCurrencyChanged();
            }
            return earned;
        }

        protected override void OnInitialize()
        {
            var save = GameManager.Instance.SaveMgr.Data;
            if (save != null && save.LastSeen <= 0)
            {
                save.LastSeen = NowMs();
            }
        }

        private void Commit()
        {
            GameManager.Instance.SaveMgr.Save();
            GameEvents.RaiseCurrencyChanged();
        }

        private long NowMs()
        {
            return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        }

        private int ToDisplayInt(double value)
        {
            if (value <= 0)
            {
                return 0;
            }
            if (value >= int.MaxValue)
            {
                return int.MaxValue;
            }
            return (int)value;
        }
        
        void IGameUpdate.OnUpdate(float deltaTime)
        {
            var idleRewardConfigData = GameRoot.Instance.IdleRewardConfigDataContainer.Data;
            var save = GameManager.Instance.SaveMgr.Data;
            if (IsInitialized == false)
                return;

            if (deltaTime <= 0f)
                return;

            if (_idleAccruing == false)
            {
                return;
            }

            save.PendingGold += IdleGoldPerSecond() * deltaTime;
            save.LastSeen = NowMs();

            _accrueSaveTimer += deltaTime;
            if (_accrueSaveTimer > idleRewardConfigData.AccrueSaveInterval)
            {
                _accrueSaveTimer = 0f;
                GameManager.Instance.SaveMgr.Save();
                GameEvents.RaiseCurrencyChanged();
            }
        }

        void IGameUpdate.OnFixedUpdate(float fixedDeltaTime)
        {
        }
    }
}
