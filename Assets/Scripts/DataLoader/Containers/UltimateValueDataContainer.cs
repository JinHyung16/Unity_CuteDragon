using System.Collections.Generic;
using Game.Utility;

namespace Game.DataLoader
{
    public class UltimateValueDataContainer : UltimateValueDataDictionaryContainer
    {
        private Dictionary<(ElpisUltimateType, UltimateValueType), float> _pairValueDict;

        public float Get(ElpisUltimateType ultimateType, UltimateValueType valueType)
        {
            var found = _pairValueDict.TryGetValue((ultimateType, valueType), out var value);
            Log.Assert(found, $"[{Name}] {ultimateType} {valueType} 행이 없다");
            return value;
        }

        public bool Has(ElpisUltimateType ultimateType, UltimateValueType valueType)
        {
            return _pairValueDict.ContainsKey((ultimateType, valueType));
        }

        public override void Clear()
        {
            _pairValueDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);
            _pairValueDict = new Dictionary<(ElpisUltimateType, UltimateValueType), float>(count);
        }

        protected override void SubCollectionAdd(int key, UltimateValueData value)
        {
            base.SubCollectionAdd(key, value);
            _pairValueDict[(value.UltimateType, value.UltimateValueType)] = value.Value;
        }
    }
}
