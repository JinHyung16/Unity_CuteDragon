using System.Collections.Generic;
using Game.Utility;

namespace Game.DataLoader
{
    public class PickupDataContainer : PickupDataDictionaryContainer
    {
        private Dictionary<ArenaPickupType, PickupData> _pickupTypeDict;

        public PickupData Get(ArenaPickupType kind)
        {
            PickupData value = null;
            if (_pickupTypeDict != null)
            {
                _pickupTypeDict.TryGetValue(kind, out value);
            }
            if (value == null)
            {
                Log.Assert(false, $"[{Name}] '{kind}' 행이 없다");
            }
            return value;
        }

        public override void Clear()
        {
            _pickupTypeDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _pickupTypeDict = new Dictionary<ArenaPickupType, PickupData>(count);
        }

        protected override void SubCollectionAdd(int key, PickupData value)
        {
            base.SubCollectionAdd(key, value);

            _pickupTypeDict.Add(value.PickupType, value);
        }
    }
}
