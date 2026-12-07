using System.Collections.Generic;

namespace Game.DataLoader
{
    public class DungeonElementDayDataContainer : DungeonElementDayDataDictionaryContainer
    {
        private Dictionary<WeekdayType, List<ElementType>> _dayDict;

        private static readonly List<ElementType> Empty = new List<ElementType>(0);

        public IReadOnlyList<ElementType> Of(WeekdayType weekday)
        {
            return _dayDict.TryGetValue(weekday, out var list) ? list : Empty;
        }

        public override void Clear()
        {
            _dayDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);
            if (_dayDict == null)
                _dayDict = new Dictionary<WeekdayType, List<ElementType>>(7);
        }

        protected override void SubCollectionAdd(int key, DungeonElementDayData value)
        {
            base.SubCollectionAdd(key, value);
            if (_dayDict.TryGetValue(value.Weekday, out var list) == false)
            {
                list = new List<ElementType>(2);
                _dayDict[value.Weekday] = list;
            }
            list.Add(value.ElementType);
        }
    }
}
