using System.Collections.Generic;
using Game.Utility;

namespace Game.DataLoader
{
    public class EliteDivisionBossSequenceDataContainer : EliteDivisionBossSequenceDataDictionaryContainer
    {
        private Dictionary<EnemyType, List<EliteDivisionBossSequenceData>> _enemyTypeDict;

        public IReadOnlyList<EliteDivisionBossSequenceData> Sequence(EnemyType type)
        {
            _enemyTypeDict.TryGetValue(type, out var list);
            if (list == null)
            {
                Log.Assert(false, $"[{Name}] 사단장 '{type}' 의 공격 순서 행이 없다");
            }
            return list;
        }

        public override void Clear()
        {
            _enemyTypeDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _enemyTypeDict = new Dictionary<EnemyType, List<EliteDivisionBossSequenceData>>(count);
        }

        protected override void SubCollectionAdd(int key, EliteDivisionBossSequenceData value)
        {
            base.SubCollectionAdd(key, value);

            if (_enemyTypeDict.TryGetValue(value.EnemyType, out var list) == false)
            {
                list = new List<EliteDivisionBossSequenceData>(4);
                _enemyTypeDict.Add(value.EnemyType, list);
            }
            list.Add(value);
            list.Sort((a, b) => a.OrderIndex.CompareTo(b.OrderIndex));
        }
    }
}
