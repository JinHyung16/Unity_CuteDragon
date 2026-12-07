using System.Collections.Generic;

namespace Game.DataLoader
{
    public class StagePhaseEnemyWeightDataContainer : StagePhaseEnemyWeightDataDictionaryContainer
    {
        private Dictionary<int, List<StagePhaseEnemyWeightData>> _phaseDict;

        public IReadOnlyList<StagePhaseEnemyWeightData> GetGroup(int stagePhaseId)
        {
            _phaseDict.TryGetValue(stagePhaseId, out var list);
            return list;
        }

        public override void Clear()
        {
            _phaseDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _phaseDict = new Dictionary<int, List<StagePhaseEnemyWeightData>>(count);
        }

        protected override void SubCollectionAdd(int key, StagePhaseEnemyWeightData value)
        {
            base.SubCollectionAdd(key, value);

            if (_phaseDict.TryGetValue(value.StagePhaseId, out var list) == false)
            {
                list = new List<StagePhaseEnemyWeightData>(6);
                _phaseDict.Add(value.StagePhaseId, list);
            }
            list.Add(value);
        }
    }
}
