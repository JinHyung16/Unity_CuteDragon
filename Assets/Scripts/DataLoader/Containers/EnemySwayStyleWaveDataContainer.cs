using System.Collections.Generic;

namespace Game.DataLoader
{
    public class EnemySwayStyleWaveDataContainer : EnemySwayStyleWaveDataDictionaryContainer
    {
        private static readonly IReadOnlyList<EnemySwayStyleWaveData> EmptyList = new EnemySwayStyleWaveData[0];

        private Dictionary<int, List<EnemySwayStyleWaveData>> _enemySwayStyleIdDict;

        public override void Clear()
        {
            _enemySwayStyleIdDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);
            _enemySwayStyleIdDict = new Dictionary<int, List<EnemySwayStyleWaveData>>(count);
        }

        protected override void SubCollectionAdd(int key, EnemySwayStyleWaveData value)
        {
            base.SubCollectionAdd(key, value);
            if (_enemySwayStyleIdDict.TryGetValue(value.EnemySwayStyleId, out var list) == false)
            {
                list = new List<EnemySwayStyleWaveData>(4);
                _enemySwayStyleIdDict.Add(value.EnemySwayStyleId, list);
            }
            var at = list.Count;
            while (at > 0 && list[at - 1].Order > value.Order)
            {
                --at;
            }
            list.Insert(at, value);
        }

        public IReadOnlyList<EnemySwayStyleWaveData> Of(int enemySwayStyleId)
        {
            return _enemySwayStyleIdDict.TryGetValue(enemySwayStyleId, out var list) ? list : EmptyList;
        }
    }
}
