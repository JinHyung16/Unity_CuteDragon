using System.Collections.Generic;

namespace Game.DataLoader
{
    public class DungeonPartDayDataContainer : DungeonPartDayDataDictionaryContainer
    {
        private Dictionary<WeekdayType, List<EquipmentPartType>> _dayDict;

        private static readonly List<EquipmentPartType> Empty = new List<EquipmentPartType>(0);

        public IReadOnlyList<EquipmentPartType> Of(WeekdayType weekday)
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
                _dayDict = new Dictionary<WeekdayType, List<EquipmentPartType>>(7);
        }

        protected override void SubCollectionAdd(int key, DungeonPartDayData value)
        {
            base.SubCollectionAdd(key, value);
            if (_dayDict.TryGetValue(value.Weekday, out var list) == false)
            {
                list = new List<EquipmentPartType>(2);
                _dayDict[value.Weekday] = list;
            }
            list.Add(value.EquipmentPartType);
        }
    }
}
