using System.Collections.Generic;
using Game.System;

namespace Game.Combat
{
    public class RunResult
    {
        public int ModeIndex;
        public int Stage;
        public bool Cleared;
        public int Purified;
        public int Kills;
        public double GoldRun;

        public int DiamondRun;

        public int DragonClawShardRun;

        public CurrencyType DragonClawShardType;
        public double ClearBonus;

        public double Earned;

        public int PurifyScore;

        public int PurifyScoreFull;

        public int MaxCombo;
        public int MaxSweep;

        public float RewardMultiplier = 1f;

        public readonly List<RunDamage> DamageList = new List<RunDamage>(16);

        public readonly List<AugmentKindType> RecommendedList = new List<AugmentKindType>(3);

        public StageRewardResult StageReward;

        public DungeonRunResult Dungeon;
    }
}
