using System;
using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;

namespace Game.System
{
    public static class ShopGacha
    {
        public static ShopGachaData DataOf(ShopGachaType gachaType)
        {
            var rows = GameRoot.Instance.ShopGachaDataContainer.AllValueList;
            for(int i = 0; i < rows.Count; ++i)
            {
                if (rows[i].ShopGachaType == gachaType)
                {
                    return rows[i];
                }
            }
            return null;
        }

        public static bool IsFreeReady(ShopGachaType gachaType)
        {
            var save = GameManager.Instance.SaveMgr.Data;
            return DataOf(gachaType).FreePullPerDay > 0
                && DailyReset.IsExpired(save.GachaTypeGachaFreeUtcTickDict.TryGetValue(gachaType, out var ticks) ? ticks : 0L);
        }

        public static int PityLeft(ShopGachaType gachaType)
        {
            var save = GameManager.Instance.SaveMgr.Data;
            var pulled = save.GachaTypeGachaPityDict.TryGetValue(gachaType, out var count) ? count : 0;
            return Math.Max(1, DataOf(gachaType).PityCount - pulled);
        }

        public static bool HasLevel(ShopGachaType gachaType)
        {
            return gachaType == ShopGachaType.Skill || gachaType == ShopGachaType.Core;
        }

        public static int PullCount(ShopGachaType gachaType)
        {
            return GameManager.Instance.SaveMgr.Data.GachaTypeGachaPullCountDict.TryGetValue(gachaType, out var count) ? count : 0;
        }

        public static int Level(ShopGachaType gachaType)
        {
            return GameRoot.Instance.ShopGachaLevelDataContainer.LevelOf(PullCount(gachaType));
        }

        public static int PullCost(ShopGachaType gachaType, int count)
        {
            switch (gachaType)
            {
                case ShopGachaType.Skill:
                    return GameManager.Instance.SkillCardMgr.PullCost(count);
                case ShopGachaType.Elpis:
                    return GameManager.Instance.ElpisMgr.PullCost(count);
                case ShopGachaType.ExclusiveWeapon:
                    return ExclusiveWeaponGacha.PullCost(count);
                default:
                    return EquipmentManager.PullCost(count);
            }
        }

        public static List<GrantResult> Pull(ShopGachaType gachaType, int count, bool free, out List<CoreSave> cores)
        {
            cores = null;
            if (free && (count != 1 || IsFreeReady(gachaType) == false))
            {
                return null;
            }
            var forceTop = PityLeft(gachaType) <= count;
            var level = Level(gachaType);
            List<GrantResult> results = null;
            var gotTop = false;
            switch (gachaType)
            {
                case ShopGachaType.Skill:
                    results = GameManager.Instance.SkillCardMgr.PullGacha(count, level, free, forceTop);
                    for(int i = 0; results != null && i < results.Count; ++i)
                    {
                        gotTop |= SkillCardManager.GradeOf((AugmentKindType)results[i].Id) == SkillGradeType.Legendary;
                    }
                    break;
                case ShopGachaType.Elpis:
                    results = GameManager.Instance.ElpisMgr.PullGacha(count, free, forceTop);
                    for(int i = 0; results != null && i < results.Count; ++i)
                    {
                        gotTop |= results[i].IsShardBundle == false;
                    }
                    break;
                case ShopGachaType.ExclusiveWeapon:
                    results = ExclusiveWeaponGacha.Pull(count, free, forceTop);
                    for(int i = 0; results != null && i < results.Count; ++i)
                    {
                        gotTop |= results[i].Shards >= ExclusiveWeaponGacha.TopShards();
                    }
                    break;
                default:
                    cores = GameManager.Instance.EquipmentMgr.Pull(count, level, free, forceTop);
                    for(int i = 0; cores != null && i < cores.Count; ++i)
                    {
                        gotTop |= cores[i].Grade == EquipmentManager.TopPullGrade;
                    }
                    if (cores != null)
                    {
                        results = new List<GrantResult>();
                    }
                    break;
            }
            if (results == null)
            {
                return null;
            }
            var save = GameManager.Instance.SaveMgr.Data;
            save.GachaTypeGachaPityDict[gachaType] = gotTop ? 0 : DataOf(gachaType).PityCount - PityLeft(gachaType) + count;
            if (HasLevel(gachaType))
            {
                save.GachaTypeGachaPullCountDict[gachaType] = PullCount(gachaType) + count;
            }
            if (free)
            {
                save.GachaTypeGachaFreeUtcTickDict[gachaType] = DailyReset.PeriodStartTicks();
                GameManager.Instance.MissionMgr.Record(MissionGoalType.ShopFreeClaim);
            }
            GameManager.Instance.MissionMgr.Record(MissionGoalType.GachaPull, count);
            GameManager.Instance.SaveMgr.Save();
            return results;
        }
    }
}
