using System.Collections.Generic;
using Game.Utility;

namespace Game.DataLoader
{
    public class EquipmentDataContainer : EquipmentDataDictionaryContainer
    {
        private readonly List<EquipmentData> _orderedList = new List<EquipmentData>(6);

        private readonly Dictionary<EquipmentPartType, EquipmentData> _partTypeDict = new Dictionary<EquipmentPartType, EquipmentData>(6);

        public IReadOnlyList<EquipmentData> OrderedList => _orderedList;

        public EquipmentData Get(EquipmentPartType partType)
        {
            _partTypeDict.TryGetValue(partType, out var value);
            Log.Assert(value != null, $"[{Name}] 부위 {partType} 행이 없다");
            return value;
        }

        public override void Clear()
        {
            _orderedList.Clear();
            _partTypeDict.Clear();
            base.Clear();
        }

        protected override void SubCollectionAdd(int key, EquipmentData value)
        {
            base.SubCollectionAdd(key, value);
            _partTypeDict[value.EquipmentPartType] = value;
            var index = 0;
            while (index < _orderedList.Count && _orderedList[index].Order < value.Order)
            {
                index++;
            }
            _orderedList.Insert(index, value);
        }
    }
}
