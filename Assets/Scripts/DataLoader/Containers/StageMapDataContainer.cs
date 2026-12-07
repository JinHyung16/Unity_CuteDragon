using System.Collections.Generic;
using Game.Utility;

namespace Game.DataLoader
{
    public class StageMapDataContainer : StageMapDataDictionaryContainer
    {
        private Dictionary<BackgroundType, StageMapData> _backgroundTypeDict;

        public StageMapData Get(BackgroundType background)
        {
            _backgroundTypeDict.TryGetValue(background, out var value);
            if (value == null)
            {
                Log.Assert(false, $"[{Name}] '{background}' 행이 없다");
            }
            return value;
        }

        public override void Clear()
        {
            _backgroundTypeDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _backgroundTypeDict = new Dictionary<BackgroundType, StageMapData>(count);
        }

        protected override void SubCollectionAdd(int key, StageMapData value)
        {
            base.SubCollectionAdd(key, value);

            _backgroundTypeDict.Add(value.BackgroundType, value);
        }
    }
}
