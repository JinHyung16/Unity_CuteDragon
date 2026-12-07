using System.Collections.Generic;
using Game.Utility;

namespace Game.DataLoader
{
    public class BloodlineDataContainer : BloodlineDataDictionaryContainer
    {
        private Dictionary<BloodlineType, BloodlineData> _bloodlineTypeDict;

        public BloodlineData Get(BloodlineType bloodlineType)
        {
            _bloodlineTypeDict.TryGetValue(bloodlineType, out var value);
            Log.Assert(value != null, $"[{Name}] DNA {bloodlineType} 행이 없다");
            return value;
        }

        public override void Clear()
        {
            _bloodlineTypeDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);
            _bloodlineTypeDict = new Dictionary<BloodlineType, BloodlineData>(count);
        }

        protected override void SubCollectionAdd(int key, BloodlineData value)
        {
            base.SubCollectionAdd(key, value);
            _bloodlineTypeDict[value.BloodlineType] = value;
        }
    }
}
