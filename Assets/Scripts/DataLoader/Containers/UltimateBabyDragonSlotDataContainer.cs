using System.Collections.Generic;
using Game.Utility;

namespace Game.DataLoader
{
    public class UltimateBabyDragonSlotDataContainer : UltimateBabyDragonSlotDataDictionaryContainer
    {
        private List<UltimateBabyDragonSlotData> _orderedList;

        public IReadOnlyList<UltimateBabyDragonSlotData> OrderedList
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
            _orderedList = new List<UltimateBabyDragonSlotData>(count);
        }

        protected override void SubCollectionAdd(int key, UltimateBabyDragonSlotData value)
        {
            base.SubCollectionAdd(key, value);
            _orderedList.Add(value);
            _orderedList.Sort((a, b) => a.Slot.CompareTo(b.Slot));
        }
    }
}
