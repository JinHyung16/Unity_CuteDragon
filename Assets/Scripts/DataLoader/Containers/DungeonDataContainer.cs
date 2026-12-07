using System.Collections.Generic;
using System.Text;

namespace Game.DataLoader
{
    public class DungeonDataContainer : DungeonDataDictionaryContainer
    {
        private Dictionary<DungeonType, DungeonData> _dungeonTypeDict;

        private List<DungeonData> _sortedList;

        public IReadOnlyList<DungeonData> SortedByOrderList => _sortedList;

        public DungeonData GetByType(DungeonType type)
        {
            _dungeonTypeDict.TryGetValue(type, out var data);
            return data;
        }

        public override void Clear()
        {
            _dungeonTypeDict?.Clear();
            _sortedList?.Clear();
            base.Clear();
        }

        public override bool Validate(out string errorMessage)
        {
            if (base.Validate(out errorMessage) == false)
            {
                return false;
            }

            var sb = new StringBuilder();
            var seen = new HashSet<DungeonType>();
            foreach (var data in _keyDict.Values)
            {
                if (seen.Add(data.DungeonType) == false)
                {
                    sb.AppendLine($"DungeonData({data.Id}) 에 DungeonType {data.DungeonType} 이 중복입니다.");
                }
            }

            errorMessage = sb.ToString();
            return errorMessage.Length == 0;
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);
            if (_dungeonTypeDict == null)
                _dungeonTypeDict = new Dictionary<DungeonType, DungeonData>(count);
            if (_sortedList == null)
                _sortedList = new List<DungeonData>(count);
        }

        protected override void SubCollectionAdd(int key, DungeonData value)
        {
            base.SubCollectionAdd(key, value);
            _dungeonTypeDict[value.DungeonType] = value;
            _sortedList.Add(value);
            _sortedList.Sort((a, b) => a.Order.CompareTo(b.Order));
        }
    }
}
