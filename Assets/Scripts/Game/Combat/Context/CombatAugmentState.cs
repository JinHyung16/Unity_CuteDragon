using System.Collections.Generic;
using Game.DataLoader;

namespace Game.Combat
{
    public class CombatAugmentState
    {
        public bool On;

        public int Level = 1;

        public double Experience;

        public double NextExperience;



        public int PendingLevels;

        public int HeldLevels;

        public int PendingSupplies;

        public List<AugmentChoice> SupplyWheelList = new List<AugmentChoice>(8);

        public int SupplyPin;

        public int SupplyCount;

        public int Picks;

        public int RerollAdsLeft;

        public int ForceEvery;

        public float ForceSeconds;

        public float ForceDamage;

        public float ForceHaste;

        public int ForceHits;

        public float ForceT;

        public object ForceOwner;

        public Dictionary<AugmentKindType, int> KindTypeStageDict = new Dictionary<AugmentKindType, int>(32);

        public List<AugmentKindType> OrderList = new List<AugmentKindType>(32);

        public HashSet<int> BreakthroughSet = new HashSet<int>();

        public Dictionary<int, int> IdUpgradeDict = new Dictionary<int, int>(32);

        public List<AugmentChoice> ChoiceList = new List<AugmentChoice>(3);

        public List<AugmentChoice> ChoiceList2 = new List<AugmentChoice>(3);

        public List<AugmentChoice> DiscardedList = new List<AugmentChoice>(9);

        public bool GradeBoost;

        public Dictionary<AugmentKindType, int> KindTypeFillDict = new Dictionary<AugmentKindType, int>(8);

        public Dictionary<AugmentKindType, int> UnseenDict = new Dictionary<AugmentKindType, int>(3);

        public Dictionary<AugmentKindType, int> NewSubRunDict = new Dictionary<AugmentKindType, int>(2);

        public Dictionary<AugmentKindType, int> NewSubGuaranteeDict = new Dictionary<AugmentKindType, int>(2);

        public List<AugmentKindType> BreakthroughWaitingList = new List<AugmentKindType>(4);

        public Dictionary<AugmentKindType, List<int>> BranchPreviewDict = new Dictionary<AugmentKindType, List<int>>(4);

        public Dictionary<AugmentKindType, int> ShownUpgradeDict = new Dictionary<AugmentKindType, int>(4);

        public Dictionary<int, double> WaveGainDict = new Dictionary<int, double>(16);

        public AugmentKindType Branching;

        public int UtilPicks;

        public bool PulseSeen;

        public readonly List<AugmentKindType> RecentUtilList = new List<AugmentKindType>(3);

        public int SubPicks;

        public int SubDue;

        public float PowerRatio = -1f;



        public CombatSkillState Skills = new CombatSkillState();


        public List<StageEnemyColorData> StageColorList = new List<StageEnemyColorData>(4);



        public int AdReviveCount;

        public int DiamondReviveCount;

        public bool Downed;

        public bool Falling;

        public float FallVy;

        public float FightY;

        public bool Rising;

        public float RiseT;

        public float RiseFromY;

        public bool RevivePrompt;
    }
}
