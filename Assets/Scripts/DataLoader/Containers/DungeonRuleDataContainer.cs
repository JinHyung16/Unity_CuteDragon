using System.Collections.Generic;

namespace Game.DataLoader
{
    public class DungeonRuleDataContainer : DungeonRuleDataDictionaryContainer
    {
        private Dictionary<DungeonType, DungeonRuleData> _typeDict;

        public DungeonRuleData Of(DungeonType type)
        {
            _typeDict.TryGetValue(type, out var data);
            return data;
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
                _typeDict = new Dictionary<DungeonType, DungeonRuleData>(count);
        }

        protected override void SubCollectionAdd(int key, DungeonRuleData value)
        {
            base.SubCollectionAdd(key, value);
            _typeDict[value.DungeonType] = value;
        }
    }
}
