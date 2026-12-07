using System.Collections.Generic;
using Game.Utility;

namespace Game.DataLoader
{
    public class EnemyDataContainer : EnemyDataDictionaryContainer
    {
        private Dictionary<EnemyType, EnemyData> _enemyTypeDict;

        public EnemyData Get(EnemyType enemyType)
        {
            EnemyData value = null;
            if (_enemyTypeDict != null)
            {
                _enemyTypeDict.TryGetValue(enemyType, out value);
            }
            if (value == null)
            {
                Log.Assert(false, $"[{Name}] '{enemyType}' 행이 없다");
            }
            return value;
        }

        public override void Clear()
        {
            _enemyTypeDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _enemyTypeDict = new Dictionary<EnemyType, EnemyData>(count);
        }

        protected override void SubCollectionAdd(int key, EnemyData value)
        {
            base.SubCollectionAdd(key, value);

            if (_enemyTypeDict.ContainsKey(value.EnemyType))
            {
                Log.Error($"[{Name}] EnemyType 이 겹친다: {value.EnemyType}");
                return;
            }
            _enemyTypeDict.Add(value.EnemyType, value);
        }
    }
}
