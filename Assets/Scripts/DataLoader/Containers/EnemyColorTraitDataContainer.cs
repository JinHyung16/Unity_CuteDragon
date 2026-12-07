using System.Collections.Generic;
using Game.Utility;

namespace Game.DataLoader
{
    public class EnemyColorTraitDataContainer : EnemyColorTraitDataDictionaryContainer
    {
        private readonly Dictionary<DragonColorType, EnemyColorTraitData> _colorTypeDict = new Dictionary<DragonColorType, EnemyColorTraitData>(8);

        public EnemyColorTraitData Of(DragonColorType colorType)
        {
            _colorTypeDict.TryGetValue(colorType, out var value);
            Log.Assert(value != null, $"[{Name}] 색 {colorType} 행이 없다");
            return value;
        }

        public bool Has(DragonColorType colorType)
        {
            return _colorTypeDict.ContainsKey(colorType);
        }

        public override void Clear()
        {
            _colorTypeDict.Clear();
            base.Clear();
        }

        protected override void SubCollectionAdd(int key, EnemyColorTraitData value)
        {
            base.SubCollectionAdd(key, value);
            _colorTypeDict[value.DragonColorType] = value;
        }
    }
}
