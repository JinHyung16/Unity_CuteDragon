using System.Collections.Generic;
using Game.Core;
using Game.System;
using Game.Utility;

namespace Game.UI
{
    public struct GachaGradeRate
    {
        public string Name;
        public double Chance;
    }

    public static class GachaRateHelper
    {
        private static readonly List<GachaGradeRate> _fromList = new List<GachaGradeRate>(8);
        private static readonly List<GachaGradeRate> _toList = new List<GachaGradeRate>(8);

        public static int MaxLevel => GameRoot.Instance.ShopGachaLevelDataContainer.MaxLevel;

        public static string LevelText(int level)
        {
            return Localization.GetString(LocalKey.Shop_GachaLevel, level);
        }

        public static float Gauge(ShopGachaType gachaType)
        {
            var levels = GameRoot.Instance.ShopGachaLevelDataContainer;
            var level = ShopGacha.Level(gachaType);
            if (level >= levels.MaxLevel)
            {
                return 1f;
            }
            var from = levels.RequiredPullCount(level);
            var to = levels.RequiredPullCount(level + 1);
            return to > from ? (float)((ShopGacha.PullCount(gachaType) - from) / (double)(to - from)) : 1f;
        }

        public static string NextText(ShopGachaType gachaType)
        {
            var level = ShopGacha.Level(gachaType);
            if (level >= MaxLevel)
            {
                return Localization.GetString(LocalKey.Shop_GachaMaxLevel);
            }
            GradeRates(gachaType, level, _fromList);
            GradeRates(gachaType, level + 1, _toList);
            for(int i = 0; i < _toList.Count; ++i)
            {
                if (_fromList[i].Chance <= 0d && _toList[i].Chance > 0d)
                {
                    return Localization.GetString(LocalKey.Shop_GachaNextGrade, _toList[i].Name);
                }
            }
            return Localization.GetString(LocalKey.Shop_GachaNextRate);
        }

        public static List<RecruitRateEntry> Entries(ShopGachaType gachaType, int level)
        {
            var entries = new List<RecruitRateEntry>(32);
            GradeRates(gachaType, level, _fromList);
            for(int i = 0; i < _fromList.Count; ++i)
            {
                entries.Add(Entry(_fromList[i].Name, Percent(_fromList[i].Chance)));
            }
            AddItems(gachaType, level, entries);
            return entries;
        }

        public static string LevelUpChange(int from, int to)
        {
            return Localization.GetString(LocalKey.Shop_GachaLevelChange, from, to);
        }

        public static string LevelUpLines(ShopGachaType gachaType, int from, int to)
        {
            GradeRates(gachaType, from, _fromList);
            GradeRates(gachaType, to, _toList);
            var lines = new List<string>(8);
            for(int i = _toList.Count - 1; i >= 0; --i)
            {
                if (_fromList[i].Chance <= 0d && _toList[i].Chance > 0d)
                {
                    lines.Add(Localization.GetString(LocalKey.Shop_GachaGradeOpened, _toList[i].Name));
                }
            }
            for(int i = _toList.Count - 1; i >= 0; --i)
            {
                if (_fromList[i].Chance > 0d && _toList[i].Chance > _fromList[i].Chance)
                {
                    lines.Add(Localization.GetString(LocalKey.Shop_GachaRateUp, _toList[i].Name,
                        PercentNumber(_fromList[i].Chance), PercentNumber(_toList[i].Chance)));
                }
            }
            return string.Join("\n", lines);
        }

        private static void GradeRates(ShopGachaType gachaType, int level, List<GachaGradeRate> result)
        {
            result.Clear();
            var root = GameRoot.Instance;
            switch (gachaType)
            {
                case ShopGachaType.Skill:
                {
                    var grades = root.SkillGradeDataContainer.AllValueList;
                    var total = 0d;
                    for(int i = 0; i < grades.Count; ++i)
                    {
                        var weight = root.SkillGachaLevelRateDataContainer.Rate(level, grades[i].SkillGradeType);
                        total += weight;
                        result.Add(new GachaGradeRate { Name = grades[i].Name, Chance = weight });
                    }
                    Normalize(result, total);
                    return;
                }
                case ShopGachaType.ExclusiveWeapon:
                {
                    var pool = ExclusiveWeaponGacha.Pool();
                    var pick = GameManager.Instance.ElpisMgr.PickId;
                    var pickup = pool.Contains(pick) ? root.ExclusiveWeaponGachaConfigDataContainer.Data.PickupChance : 0d;
                    for(int i = 0; i < pool.Count; ++i)
                    {
                        var chance = (1d - pickup) / pool.Count + (pool[i] == pick ? pickup : 0d);
                        result.Add(new GachaGradeRate { Name = ExclusiveWeapons.Of(pool[i]).Name, Chance = chance });
                    }
                    return;
                }
                default:
                {
                    var grades = root.CoreGradeDataContainer.AllValueList;
                    var total = 0d;
                    for(int i = 0; i < grades.Count; ++i)
                    {
                        var rate = root.CoreGachaLevelRateDataContainer.Rate(level, grades[i].CoreGradeType);
                        total += rate;
                        result.Add(new GachaGradeRate { Name = grades[i].Name, Chance = rate });
                    }
                    Normalize(result, total);
                    return;
                }
            }
        }

        private static void AddItems(ShopGachaType gachaType, int level, List<RecruitRateEntry> entries)
        {
            var root = GameRoot.Instance;
            switch (gachaType)
            {
                case ShopGachaType.Skill:
                {
                    var pool = SkillCardManager.GachaPool(level);
                    var total = 0d;
                    for(int i = 0; i < pool.Count; ++i)
                    {
                        total += SkillCardManager.WeightAt(level, pool[i]);
                    }
                    for(int i = 0; i < pool.Count && total > 0d; ++i)
                    {
                        entries.Add(Entry(SkillCardHelper.Name(pool[i]), Percent(SkillCardManager.WeightAt(level, pool[i]) / total)));
                    }
                    return;
                }
            }
        }

        private static void Normalize(List<GachaGradeRate> rates, double total)
        {
            for(int i = 0; i < rates.Count; ++i)
            {
                var rate = rates[i];
                rate.Chance = total > 0d ? rate.Chance / total : 0d;
                rates[i] = rate;
            }
        }

        private static string Percent(double chance)
        {
            return UIFormat.PercentTrimmed(chance * 100d, 3);
        }

        private static string PercentNumber(double chance)
        {
            return Percent(chance).TrimEnd('%');
        }

        private static RecruitRateEntry Entry(string name, string percent)
        {
            return new RecruitRateEntry { Name = name, PercentText = percent };
        }
    }
}
