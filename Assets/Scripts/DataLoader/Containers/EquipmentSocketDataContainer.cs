using System.Collections.Generic;

namespace Game.DataLoader
{
    public class EquipmentSocketDataContainer : EquipmentSocketDataDictionaryContainer
    {
        private readonly List<EquipmentSocketData> _orderedList = new List<EquipmentSocketData>(5);

        public IReadOnlyList<EquipmentSocketData> OrderedList => _orderedList;

        public int OpenCount(int level)
        {
            var count = 0;
            for(int i = 0; i < _orderedList.Count; ++i)
            {
                if (_orderedList[i].UnlockLevel <= level)
                {
                    count++;
                }
            }
            return count;
        }

        public override void Clear()
        {
            _orderedList.Clear();
            base.Clear();
        }

        protected override void SubCollectionAdd(int key, EquipmentSocketData value)
        {
            base.SubCollectionAdd(key, value);
            var index = 0;
            while (index < _orderedList.Count && _orderedList[index].SocketNumber < value.SocketNumber)
            {
                index++;
            }
            _orderedList.Insert(index, value);
        }
    }
}
