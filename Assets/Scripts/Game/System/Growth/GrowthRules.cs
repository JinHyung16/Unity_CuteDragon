using System;
using Game.Core;

namespace Game.System
{
    public static class GrowthRules
    {
        public static int LevelCapAt(int stars)
        {
            var growthLevelDataContainer = GameRoot.Instance.GrowthLevelDataContainer;
            if (stars >= GameRoot.Instance.ElpisStarCostDataContainer.MaxStar)
            {
                return Math.Min(growthLevelDataContainer.Count, OpenDifficulty().ElpisMaxLevel);
            }
            return Math.Min(growthLevelDataContainer.Count, PerStar() * (stars + 1));
        }

        private static int PerStar()
        {
            return GameRoot.Instance.ConstantDataContainer.GetInt(ConstantType.GrowthLevelPerStar);
        }

        private static DataLoader.DifficultyData OpenDifficulty()
        {
            var difficulty = GameManager.Instance.DifficultyMgr;
            var rows = GameRoot.Instance.DifficultyDataContainer.AllValueList;
            for(int mode = rows.Count - 1; mode > 0; --mode)
            {
                if (difficulty.IsDifficultyUnlocked(mode))
                {
                    return rows[mode];
                }
            }
            return rows[0];
        }

        public static int LevelUpCost(int level)
        {
            return GameRoot.Instance.GrowthLevelDataContainer.Get(level).Cost;
        }

        public static double Multiplier(int level, int stars)
        {
            var levelData = GameRoot.Instance.GrowthLevelDataContainer.Get(level);
            var starData = GameRoot.Instance.GrowthStarDataContainer.Get(stars);
            return (1.0 + levelData.Bonus) * (1.0 + starData.Bonus);
        }
    }
}
