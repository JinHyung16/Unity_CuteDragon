using System.Collections.Generic;
using Game.Utility;

namespace Game.DataLoader
{
    public class StageMapRegionDataContainer : StageMapRegionDataDictionaryContainer
    {
        private Dictionary<MapRegionType, StageMapRegionData> _regionTypeDict;

        public StageMapRegionData Get(MapRegionType region)
        {
            _regionTypeDict.TryGetValue(region, out var value);
            if (value == null)
            {
                Log.Assert(false, $"[{Name}] '{region}' 행이 없다");
            }
            return value;
        }

        public override void Clear()
        {
            _regionTypeDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _regionTypeDict = new Dictionary<MapRegionType, StageMapRegionData>(count);
        }

        protected override void SubCollectionAdd(int key, StageMapRegionData value)
        {
            base.SubCollectionAdd(key, value);

            _regionTypeDict.Add(value.MapRegionType, value);
        }
    }
}
