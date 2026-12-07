using System.Collections.Generic;
using Game.Utility;

namespace Game.DataLoader
{
    public class EnemyColorDataContainer : EnemyColorDataDictionaryContainer
    {
        private Dictionary<EnemyType, Dictionary<DragonColorType, EnemyColorData>> _enemyTypeDict;

        private Dictionary<EnemyType, List<DragonColorType>> _enemyTypeColorDict;

        public bool TryGet(EnemyType enemyType, DragonColorType colorType, out EnemyColorData value)
        {
            value = null;
            return _enemyTypeDict != null
                && _enemyTypeDict.TryGetValue(enemyType, out var byColor)
                && byColor.TryGetValue(colorType, out value);
        }

        public bool TryPickRandom(EnemyType enemyType, out DragonColorType colorType)
        {
            colorType = DragonColorType.None;
            if (_enemyTypeColorDict == null || _enemyTypeColorDict.TryGetValue(enemyType, out var colors) == false)
            {
                return false;
            }
            colorType = colors[RandomUtil.Range(0, colors.Count)];
            return true;
        }

        public List<DragonColorType> Colors(EnemyType enemyType)
        {
            if (_enemyTypeColorDict == null || _enemyTypeColorDict.TryGetValue(enemyType, out var colors) == false)
            {
                return null;
            }
            return colors;
        }

        public override void Clear()
        {
            _enemyTypeDict?.Clear();
            _enemyTypeColorDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _enemyTypeDict = new Dictionary<EnemyType, Dictionary<DragonColorType, EnemyColorData>>(8);
            _enemyTypeColorDict = new Dictionary<EnemyType, List<DragonColorType>>(8);
        }

        protected override void SubCollectionAdd(int key, EnemyColorData value)
        {
            base.SubCollectionAdd(key, value);

            if (_enemyTypeDict.TryGetValue(value.EnemyType, out var byColor) == false)
            {
                byColor = new Dictionary<DragonColorType, EnemyColorData>(8);
                _enemyTypeDict.Add(value.EnemyType, byColor);
                _enemyTypeColorDict.Add(value.EnemyType, new List<DragonColorType>(8));
            }
            if (byColor.ContainsKey(value.DragonColorType))
            {
                Log.Error($"[{Name}] {value.EnemyType} · {value.DragonColorType} 줄이 겹친다");
                return;
            }
            byColor.Add(value.DragonColorType, value);
            _enemyTypeColorDict[value.EnemyType].Add(value.DragonColorType);
        }
    }
}
