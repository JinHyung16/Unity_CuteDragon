using System.Collections.Generic;

namespace Game.System
{
    public class StageRewardResult
    {
        public int ReachGold;
        public int WaveDiamond;
        public int NewMilestones;
        public bool FirstClear;
        public int ClearDiamond;
        public AugmentKindType ShardCard = AugmentKindType.None;
        public int Shards;
        public int ChapterGold;
        public CurrencyType EquipmentTicket;
        public int EquipmentTickets;
        public List<CoreSave> CoreList = new List<CoreSave>();
        public int BloodStones;
        public CurrencyType EnhanceShardType;
        public int EnhanceShards;
        public int EnhanceGold;
    }
}
