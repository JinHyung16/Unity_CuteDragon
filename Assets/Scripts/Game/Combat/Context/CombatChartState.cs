using System.Collections.Generic;
using Game.DataLoader;

namespace Game.Combat
{
    public class CombatChartState
    {
        public bool On;

        public int NodeId = -1;

        public ChartNodeType NodeKind;

        public bool NodeDone = true;

        public float NodeStartTime;

        public bool WaveActive;

        public int VertWaveN;
        public ChartEntryType VertEntry;

        public int VertCols;
        public EnemyFormationType VertShape;
        public int VertPlanned;
        public float VertSlotW;
        public float VertSlotH;
        public bool VertPacked;
        public int VertCapacity;
        public List<DragonColorType> VertGroupMixList = new List<DragonColorType>(4);
        public int VertCount;
        public int VertEliteCount;
        public float VertHomingT = -1f;
        public int VertLineLeft;

        public int VertLineSize;

        public int VertLineBatch;

        public int VertAssassinLeft;

        public DataLoader.AssassinPathData VertAssassinRow;

        public float VertAssassinSide;

        public float VertAssassinStart;

        public float VertAssassinNext;
        public float VertLineX;

        public float VertBlockX;

        public readonly Dictionary<int, int> IdVertGroupCycleDict = new Dictionary<int, int>(8);

        public readonly Dictionary<int, float> IdVertGroupLaneDict = new Dictionary<int, float>(8);
        public int VertGroupIndex;
        public bool VertLineFlip;
        public int VertLineBase;
        public readonly List<float> VertSpotXList = new List<float>(4);
        public readonly List<int> VertSpotBaseList = new List<int>(4);
        public int VertSpotNext;
        public readonly List<DragonColorType> VertWaveColorList = new List<DragonColorType>(4);
        public readonly List<DragonColorType> VertLineColorList = new List<DragonColorType>(4);
        public readonly List<DragonColorType> VertDropColorList = new List<DragonColorType>(4);
        public float VertDropDepth;

        public int WaveIndex;

        public int WaveSize;

        public float WaveCooldown;

        public int WaveEliteCount;

        public int BackDivisionWave;

        public int BackDivisionLastWave;

        public bool WaveBackDivision;

        public bool SlimeNoticeDone;

        public int SoloEliteCount;

        public bool FeatureShown;

        public int WaveNumber;

        public bool FinalOut;

        public bool FinalNode;

        public readonly List<WaveSender> SenderList = new List<WaveSender>(4);

        public readonly List<QueuedMob> GunnerList = new List<QueuedMob>(8);

        public float GunnerDelayT;

        public IReadOnlyList<StagePhaseEnemyWeightData> WaveMixList;

        public float StageCamX;

        public float StageCamY;

        public float StageStartT;

        public float GuideHoldT;

        public int AdvanceWave = -1;

        public float BattleClock = -1f;

        public int SupplyLeadWave;

        public float AdvanceEnterT;

        public float RestSeconds;

        public float WaveElapsed;

        public bool WaveRushed;

        public int StallLast = -1;

        public int TraitPickWave = -1;

        public EnemyBehaviorType TraitPick;

        public float StallT;

        public bool StallShown;

        public int AmbushCount;

        public float AttackMultiplier = 1f;

        public float GuideSweepT;

        public bool AmbushDone;

        public float WaveStartTime;

        public float LastPickTime = -1f;

        public float WarnFlashT;

        public bool RestWarn;

        public bool FinalRest;

        public readonly CorruptedCoreState Core = new CorruptedCoreState();

        public float WarnFlashSide;

        public float NextEntrySide;

        public bool NextEntryWide;

        public bool NextEntryPending;

        public bool StageCleared;

        public KeypointState Keypoint = new KeypointState();

        public bool SupplySlimeDue;

        public int SupplySlimeExtraWave;

        public int SupplySlimeWave;

        public int SupplySlimeSecondWave;

        public List<BabyDragon> BabyDragonList = new List<BabyDragon>(5);

        public BabyDragonPhase BabyDragonPhase;

        public float BabyDragonElapsed;

        public float BabyDragonMultiplier = 1f;
    }
}
