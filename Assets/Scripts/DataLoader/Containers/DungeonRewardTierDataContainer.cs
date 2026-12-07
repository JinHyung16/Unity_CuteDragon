using System.Collections.Generic;

namespace Game.DataLoader
{
    public class DungeonRewardTierDataContainer : DungeonRewardTierDataDictionaryContainer
    {
        private Dictionary<DungeonType, List<DungeonRewardTierData>> _typeDict;

        private static readonly List<DungeonRewardTierData> Empty = new List<DungeonRewardTierData>(0);

        public IReadOnlyList<DungeonRewardTierData> Of(DungeonType type)
        {
            return _typeDict.TryGetValue(type, out var list) ? list : Empty;
        }

        public int TierAt(DungeonType type, double value)
        {
            var list = Of(type);
            var tier = 0;
            for(int i = 0; i < list.Count; ++i)
            {
                if (value >= list[i].Threshold)
                {
                    tier = list[i].Tier;
                }
            }
            return tier;
        }

        public double Interpolated(DungeonType type, double score)
        {
            var list = Of(type);
            if (list.Count == 0 || score <= 0d)
            {
                return 0d;
            }
            var floorThreshold = 0d;
            var floorReward = 0d;
            for(int i = 0; i < list.Count; ++i)
            {
                var row = list[i];
                if (score < row.Threshold)
                {
                    var span = row.Threshold - floorThreshold;
                    return span > 0d ? floorReward + (row.RewardAmount - floorReward) * (score - floorThreshold) / span : floorReward;
                }
                floorThreshold = row.Threshold;
                floorReward = row.RewardAmount;
            }
            return floorReward;
        }

        public DungeonRewardTierData Tier(DungeonType type, int tier)
        {
            var list = Of(type);
            for(int i = 0; i < list.Count; ++i)
            {
                if (list[i].Tier == tier)
                {
                    return list[i];
                }
            }
            return null;
        }

        public override void Clear()
        {
            _typeDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);
            if (_typeDict == null)
                _typeDict = new Dictionary<DungeonType, List<DungeonRewardTierData>>(4);
        }

        protected override void SubCollectionAdd(int key, DungeonRewardTierData value)
        {
            base.SubCollectionAdd(key, value);
            if (_typeDict.TryGetValue(value.DungeonType, out var list) == false)
            {
                list = new List<DungeonRewardTierData>();
                _typeDict[value.DungeonType] = list;
            }
            list.Add(value);
            list.Sort((a, b) => a.Tier.CompareTo(b.Tier));
        }
    }
}
