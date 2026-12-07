using System.Collections.Generic;

namespace Game.System
{
    public struct DungeonSweepPreview
    {
        public bool HasRecord;
        public int Cost;
        public int Tier;
        public double Score;
        public int Amount;
        public CurrencyType Currency;
    }

    public class DungeonRunResult
    {
        public DungeonType DungeonType;
        public bool Cleared;
        public bool Swept;
        public float Seconds;
        public int FirstClearDiamond;
        public int Gold;
        public int DragonClawShards;
        public CurrencyType DragonClawShardType = CurrencyType.FireClawShard;
        public bool Challenge;
        public double Score;
        public int Tier;
        public int BestTier;
        public double BestScore;
        public bool NewBestTier;
        public ElementType Element;
        public EquipmentPartType PartA;
        public EquipmentPartType PartB;
        public Dictionary<EquipmentPartType, int> TicketDict = new Dictionary<EquipmentPartType, int>();
    }
}
