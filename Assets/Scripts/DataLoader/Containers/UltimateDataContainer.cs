using System.Collections.Generic;
using Game.Utility;

namespace Game.DataLoader
{
    public class UltimateDataContainer : UltimateDataDictionaryContainer
    {
        private Dictionary<ElpisUltimateType, UltimateData> _ultimateTypeDict;

        public UltimateData Get(ElpisUltimateType type)
        {
            _ultimateTypeDict.TryGetValue(type, out var value);
            Log.Assert(value != null, $"[{Name}] {type} 행이 없다");
            return value;
        }

        public override void Clear()
        {
            _ultimateTypeDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);
            _ultimateTypeDict = new Dictionary<ElpisUltimateType, UltimateData>(count);
        }

        protected override void SubCollectionAdd(int key, UltimateData value)
        {
            base.SubCollectionAdd(key, value);
            _ultimateTypeDict[value.UltimateType] = value;
        }
    }
}
