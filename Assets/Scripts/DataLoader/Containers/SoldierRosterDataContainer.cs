using System.Collections.Generic;
using Game.Utility;

namespace Game.DataLoader
{
    public class SoldierRosterDataContainer : SoldierRosterDataDictionaryContainer
    {
        private List<SoldierRosterData> _orderedList;

        public IReadOnlyList<SoldierRosterData> OrderedList
        {
            get
            {
                if (_orderedList == null)
                {
                    Log.Assert(false, $"[{Name}] 로드 전 접근");
                }
                return _orderedList;
            }
        }

        public override void Clear()
        {
            _orderedList?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _orderedList = new List<SoldierRosterData>(count);
        }

        protected override void SubCollectionAdd(int key, SoldierRosterData value)
        {
            base.SubCollectionAdd(key, value);

            _orderedList.Add(value);
            _orderedList.Sort((a, b) => a.Id.CompareTo(b.Id));
        }
    }
}
