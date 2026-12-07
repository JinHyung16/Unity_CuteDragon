using System;
using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;

namespace Game.System
{
    public enum ElementEnhanceResultType
    {
        Upgraded,
        NotEnoughShards,
        NotEnoughGold,
        Maxed,
    }

    public class ElementEnhanceManager : BaseManager
    {
        private readonly Dictionary<ElementType, double> _elementTypeDamageRateDict = new Dictionary<ElementType, double>(7);
        private readonly Dictionary<ElementType, double> _elementTypeMatchupRateDict = new Dictionary<ElementType, double>(7);
        private readonly Dictionary<int, double> _idSkillRateDict = new Dictionary<int, double>(16);

        public int Level(ElementType elementType)
        {
            return Save.ElementTypeElementEnhanceElementLevelDict.TryGetValue(elementType, out var level) ? Math.Max(1, level) : 1;
        }

        public bool IsMaxed(ElementType elementType)
        {
            var elementEnhanceTierDataContainer = GameRoot.Instance.ElementEnhanceTierDataContainer;
            return Level(elementType) >= elementEnhanceTierDataContainer.MaxLevel;
        }

        public ElementEnhanceTierData Tier(ElementType elementType)
        {
            var elementEnhanceTierDataContainer = GameRoot.Instance.ElementEnhanceTierDataContainer;
            return elementEnhanceTierDataContainer.TierOfLevel(Level(elementType));
        }

        public int Cost(ElementType elementType)
        {
            var elementEnhanceTierDataContainer = GameRoot.Instance.ElementEnhanceTierDataContainer;
            return elementEnhanceTierDataContainer.TierOfLevel(Math.Min(elementEnhanceTierDataContainer.MaxLevel, Level(elementType) + 1)).ShardCost;
        }

        public long GoldCost(ElementType elementType)
        {
            var elementEnhanceTierDataContainer = GameRoot.Instance.ElementEnhanceTierDataContainer;
            return elementEnhanceTierDataContainer.TierOfLevel(Math.Min(elementEnhanceTierDataContainer.MaxLevel, Level(elementType) + 1)).GoldCost;
        }

        public double DamageRate(ElementType elementType)
        {
            if (elementType == ElementType.None)
            {
                return 0.0;
            }
            if (_elementTypeDamageRateDict.TryGetValue(elementType, out var rate) == false)
            {
                rate = Accumulate(Level(elementType), true);
                _elementTypeDamageRateDict[elementType] = rate;
            }
            return rate;
        }

        public double MatchupRate(ElementType elementType)
        {
            if (elementType == ElementType.None)
            {
                return 0.0;
            }
            if (_elementTypeMatchupRateDict.TryGetValue(elementType, out var rate) == false)
            {
                rate = Accumulate(Level(elementType), false);
                _elementTypeMatchupRateDict[elementType] = rate;
            }
            return rate;
        }

        public double NextDamageRate(ElementType elementType)
        {
            var elementEnhanceTierDataContainer = GameRoot.Instance.ElementEnhanceTierDataContainer;
            return Accumulate(Math.Min(elementEnhanceTierDataContainer.MaxLevel, Level(elementType) + 1), true);
        }

        public double NextMatchupRate(ElementType elementType)
        {
            var elementEnhanceTierDataContainer = GameRoot.Instance.ElementEnhanceTierDataContainer;
            return Accumulate(Math.Min(elementEnhanceTierDataContainer.MaxLevel, Level(elementType) + 1), false);
        }

        public double NextSkillDamageGain(ElementType elementType, int baseSkillId)
        {
            var rows = GameRoot.Instance.ElementEnhanceSkillDataContainer.RowsOf(elementType);
            var gain = 0.0;
            for(int i = 0; i < rows.Count; ++i)
            {
                if (rows[i].SkillId == baseSkillId && TierEndLevel(rows[i].Tier) == Level(elementType) + 1)
                {
                    gain += TierRow(rows[i].Tier).SkillDamageRate;
                }
            }
            return gain;
        }

        public double SkillDamageRate(int baseSkillId)
        {
            if (_idSkillRateDict.TryGetValue(baseSkillId, out var rate))
            {
                return rate;
            }
            rate = 0.0;
            var rows = GameRoot.Instance.ElementEnhanceSkillDataContainer.AllValueList;
            for(int i = 0; i < rows.Count; ++i)
            {
                if (rows[i].SkillId == baseSkillId && IsTierFilled(rows[i].ElementType, rows[i].Tier))
                {
                    rate += TierRow(rows[i].Tier).SkillDamageRate;
                }
            }
            _idSkillRateDict[baseSkillId] = rate;
            return rate;
        }

        public bool IsTierFilled(ElementType elementType, int tier)
        {
            return Level(elementType) >= TierEndLevel(tier);
        }

        private static int TierEndLevel(int tier)
        {
            var elementEnhanceTierDataContainer = GameRoot.Instance.ElementEnhanceTierDataContainer;
            var end = 0;
            var ordered = elementEnhanceTierDataContainer.OrderedList;
            for(int i = 0; i < ordered.Count && ordered[i].Tier <= tier; ++i)
            {
                end += ordered[i].LevelCount;
            }
            return end;
        }

        public ElementEnhanceResultType Upgrade(ElementType elementType)
        {
            if (IsMaxed(elementType))
            {
                return ElementEnhanceResultType.Maxed;
            }
            var economy = GameManager.Instance.EconomyMgr;
            var shard = EconomyManager.ClawShardOf(elementType);
            if (economy.Amount(shard) < Cost(elementType))
            {
                return ElementEnhanceResultType.NotEnoughShards;
            }
            if (economy.Gold < GoldCost(elementType))
            {
                return ElementEnhanceResultType.NotEnoughGold;
            }
            economy.TrySpend(shard, Cost(elementType));
            economy.TrySpendGold(GoldCost(elementType));
            Save.ElementTypeElementEnhanceElementLevelDict[elementType] = Level(elementType) + 1;
            ClearCache();
            GameManager.Instance.SaveMgr.Save();
            return ElementEnhanceResultType.Upgraded;
        }

        protected override void OnInitialize()
        {
            GameEvents.OnSaveLoaded += ClearCache;
        }

        protected override void OnDispose()
        {
            GameEvents.OnSaveLoaded -= ClearCache;
        }

        private void ClearCache()
        {
            _elementTypeDamageRateDict.Clear();
            _elementTypeMatchupRateDict.Clear();
            _idSkillRateDict.Clear();
        }

        private static double Accumulate(int level, bool damage)
        {
            var elementEnhanceTierDataContainer = GameRoot.Instance.ElementEnhanceTierDataContainer;
            var total = 0.0;
            var start = 1;
            var ordered = elementEnhanceTierDataContainer.OrderedList;
            for(int i = 0; i < ordered.Count; ++i)
            {
                var tier = ordered[i];
                var end = start + tier.LevelCount - 1;
                var raised = Math.Min(level, end) - Math.Max(2, start) + 1;
                if (raised > 0)
                {
                    total += raised * (damage ? tier.DamageRatePerLevel : tier.MatchupRatePerLevel);
                }
                start = end + 1;
            }
            return total;
        }

        private static ElementEnhanceTierData TierRow(int tier)
        {
            var elementEnhanceTierDataContainer = GameRoot.Instance.ElementEnhanceTierDataContainer;
            var ordered = elementEnhanceTierDataContainer.OrderedList;
            for(int i = 0; i < ordered.Count; ++i)
            {
                if (ordered[i].Tier == tier)
                {
                    return ordered[i];
                }
            }
            return null;
        }

        private static SaveData Save => GameManager.Instance.SaveMgr.Data;
    }
}
