using System.Collections.Generic;
using Game.DataLoader;

namespace Game.Combat
{
    public class LegionBossState
    {
        public int Variant;

        public float T;

        public double SpawnAt;

        public float Cooldown;

        public int PatternIndex;

        public int Form = 1;

        public readonly BossSteps Steps = new BossSteps();

        public BossMoveState Move = new BossMoveState();

        public float BusyT;

        public readonly List<EnemyShot> ShadowList = new List<EnemyShot>(4);

        public LegionBossPatternData ShadowRow;

        public readonly List<float> ShadowTimerList = new List<float>(4);

        public float ShadowGrowT;

        public bool ShadowGrown;

        public LegionBossPatternData RiverRow;

        public int RiverGroup;

        public float RiverAge;

        public float RiverLeft;

        public float RiverRight;

        public float RiverTop;

        public int RiverRows;

        public float RiverGapX;

        public float RiverNextGapX;

        public float RiverWarnT;

        public readonly List<LegionBossTrick> TrickList = new List<LegionBossTrick>(4);

        public readonly List<EnemyShot> DreamList = new List<EnemyShot>(4);

        public readonly List<float> DreamRespawnList = new List<float>(4);

        public readonly List<int> DreamSlotList = new List<int>(4);

        public LegionBossPatternData DreamRow;

        public float DreamLifeT;
    }
}
