using System.Collections.Generic;

namespace Game.DataLoader
{
    public class EnemyBehaviorDataContainer : EnemyBehaviorDataDictionaryContainer
    {
        private readonly Dictionary<EnemyType, Dictionary<DragonColorType, EnemyBehaviorData>> _typeDict = new Dictionary<EnemyType, Dictionary<DragonColorType, EnemyBehaviorData>>(8);

        public EnemyBehaviorData Of(EnemyType enemyType, DragonColorType colorType)
        {
            return _typeDict.TryGetValue(enemyType, out var byColor) && byColor.TryGetValue(colorType, out var value) ? value : null;
        }

        public override void Clear()
        {
            _typeDict.Clear();
            base.Clear();
        }

        protected override void SubCollectionAdd(int key, EnemyBehaviorData value)
        {
            base.SubCollectionAdd(key, value);
            if (_typeDict.TryGetValue(value.EnemyType, out var byColor) == false)
            {
                byColor = new Dictionary<DragonColorType, EnemyBehaviorData>(4);
                _typeDict[value.EnemyType] = byColor;
            }
            byColor[value.DragonColorType] = value;
        }
    }
}
