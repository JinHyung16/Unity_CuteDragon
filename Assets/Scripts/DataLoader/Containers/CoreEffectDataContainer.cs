using System.Collections.Generic;

namespace Game.DataLoader
{
    public class CoreEffectDataContainer : CoreEffectDataDictionaryContainer
    {
        private readonly Dictionary<EquipmentPartType, List<CoreEffectData>> _partTypeDict = new Dictionary<EquipmentPartType, List<CoreEffectData>>(6);

        private static readonly List<CoreEffectData> EmptyList = new List<CoreEffectData>();

        public IReadOnlyList<CoreEffectData> OfPart(EquipmentPartType partType)
        {
            return _partTypeDict.TryGetValue(partType, out var list) ? list : EmptyList;
        }

        public override void Clear()
        {
            _partTypeDict.Clear();
            base.Clear();
        }

        protected override void SubCollectionAdd(int key, CoreEffectData value)
        {
            base.SubCollectionAdd(key, value);
            if (_partTypeDict.TryGetValue(value.EquipmentPartType, out var list) == false)
            {
                list = new List<CoreEffectData>(8);
                _partTypeDict[value.EquipmentPartType] = list;
            }
            list.Add(value);
        }
    }
}
