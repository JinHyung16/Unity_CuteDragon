using System.Collections.Generic;
using Game.Utility;

namespace Game.DataLoader
{
    public class ElementEnhanceTierDataContainer : ElementEnhanceTierDataDictionaryContainer
    {
        private readonly List<ElementEnhanceTierData> _orderedList = new List<ElementEnhanceTierData>(10);

        public IReadOnlyList<ElementEnhanceTierData> OrderedList => _orderedList;

        public int MaxLevel { get; private set; }

        public ElementEnhanceTierData TierOfLevel(int level)
        {
            var end = 0;
            for(int i = 0; i < _orderedList.Count; ++i)
            {
                end += _orderedList[i].LevelCount;
                if (level <= end)
                {
                    return _orderedList[i];
                }
            }
            Log.Assert(false, $"[{Name}] 레벨 '{level}' 의 티어가 없다");
            return _orderedList.Count > 0 ? _orderedList[_orderedList.Count - 1] : null;
        }

        public override void Clear()
        {
            _orderedList.Clear();
            MaxLevel = 0;
            base.Clear();
        }

        protected override void SubCollectionAdd(int key, ElementEnhanceTierData value)
        {
            base.SubCollectionAdd(key, value);
            var index = 0;
            while (index < _orderedList.Count && _orderedList[index].Tier < value.Tier)
            {
                index++;
            }
            _orderedList.Insert(index, value);
            MaxLevel += value.LevelCount;
        }
    }
}
