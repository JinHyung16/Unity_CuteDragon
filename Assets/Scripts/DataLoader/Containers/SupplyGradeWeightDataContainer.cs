using System.Collections.Generic;

namespace Game.DataLoader
{
    public class SupplyGradeWeightDataContainer : SupplyGradeWeightDataDictionaryContainer
    {
        private static readonly List<SupplyGradeWeightData> EmptyList = new List<SupplyGradeWeightData>();

        private Dictionary<EnemyType, List<SupplyGradeWeightData>> _enemyTypeDict;

        public List<SupplyGradeWeightData> Of(EnemyType enemyType)
        {
            return _enemyTypeDict.TryGetValue(enemyType, out var rows) ? rows : EmptyList;
        }

        public override void Clear()
        {
            _enemyTypeDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _enemyTypeDict = new Dictionary<EnemyType, List<SupplyGradeWeightData>>();
        }

        protected override void SubCollectionAdd(int key, SupplyGradeWeightData value)
        {
            base.SubCollectionAdd(key, value);

            if (_enemyTypeDict.TryGetValue(value.EnemyType, out var rows) == false)
            {
                rows = new List<SupplyGradeWeightData>(4);
                _enemyTypeDict.Add(value.EnemyType, rows);
            }
            rows.Add(value);
        }
    }
}
