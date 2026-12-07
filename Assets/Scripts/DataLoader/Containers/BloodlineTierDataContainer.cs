using System.Collections.Generic;
using Game.Utility;

namespace Game.DataLoader
{
    public class BloodlineTierDataContainer : BloodlineTierDataDictionaryContainer
    {
        private List<BloodlineTierData> _orderedList;

        public int MaxTier => _orderedList.Count;

        public IReadOnlyList<BloodlineTierData> OrderedList => _orderedList;

        public BloodlineTierData GetTier(int tier)
        {
            Log.Assert(tier >= 1 && tier <= _orderedList.Count, $"[{Name}] 단계 {tier} 행이 없다");
            return _orderedList[tier - 1];
        }

        public override void Clear()
        {
            _orderedList?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);
            _orderedList = new List<BloodlineTierData>(count);
        }

        protected override void SubCollectionAdd(int key, BloodlineTierData value)
        {
            base.SubCollectionAdd(key, value);
            _orderedList.Add(value);
            _orderedList.Sort((a, b) => a.Tier.CompareTo(b.Tier));
        }
    }
}
