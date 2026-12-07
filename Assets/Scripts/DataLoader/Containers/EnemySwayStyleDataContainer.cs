using System.Collections.Generic;

namespace Game.DataLoader
{
    public class EnemySwayStyleDataContainer : EnemySwayStyleDataDictionaryContainer
    {
        private Dictionary<EnemySwayType, EnemySwayStyleData> _enemySwayTypeDict;

        public override void Clear()
        {
            _enemySwayTypeDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);
            _enemySwayTypeDict = new Dictionary<EnemySwayType, EnemySwayStyleData>(count);
        }

        protected override void SubCollectionAdd(int key, EnemySwayStyleData value)
        {
            base.SubCollectionAdd(key, value);
            _enemySwayTypeDict[value.EnemySwayType] = value;
        }

        public EnemySwayStyleData Of(EnemySwayType enemySwayType)
        {
            _enemySwayTypeDict.TryGetValue(enemySwayType, out var value);
            return value;
        }
    }
}
