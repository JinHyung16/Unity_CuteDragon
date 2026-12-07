using System.Collections.Generic;
using Game.Utility;

namespace Game.DataLoader
{
    public class BombDataContainer : BombDataDictionaryContainer
    {
        private Dictionary<BombType, BombData> _bombTypeDict;

        private readonly Dictionary<DragonColorType, BombData> _colorTypeDict = new Dictionary<DragonColorType, BombData>(8);

        public BombData Of(DragonColorType colorType)
        {
            _colorTypeDict.TryGetValue(colorType, out var value);
            Log.Assert(value != null, $"[{Name}] 색 {colorType} 폭탄 행이 없다");
            return value;
        }

        public BombData Get(BombType bombType)
        {
            BombData value = null;
            if (_bombTypeDict != null)
            {
                _bombTypeDict.TryGetValue(bombType, out value);
            }
            if (value == null)
            {
                Log.Assert(false, $"[{Name}] '{bombType}' 행이 없다");
            }
            return value;
        }

        public override void Clear()
        {
            _bombTypeDict?.Clear();
            _colorTypeDict.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _bombTypeDict = new Dictionary<BombType, BombData>(count);
        }

        protected override void SubCollectionAdd(int key, BombData value)
        {
            base.SubCollectionAdd(key, value);

            if (_bombTypeDict.ContainsKey(value.BombType))
            {
                Log.Error($"[{Name}] BombType 이 겹친다: {value.BombType}");
                return;
            }
            _bombTypeDict.Add(value.BombType, value);
            _colorTypeDict[value.DragonColorType] = value;
        }
    }
}
