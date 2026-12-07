using System.Collections.Generic;

namespace Game.DataLoader
{
    public class StageChargeWaveDataContainer : StageChargeWaveDataDictionaryContainer
    {
        private Dictionary<int, StageChargeWaveData> _stageDict;

        public StageChargeWaveData GetByStage(int stageId)
        {
            return _stageDict.TryGetValue(stageId, out var value) ? value : null;
        }

        public override void Clear()
        {
            _stageDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _stageDict = new Dictionary<int, StageChargeWaveData>(count);
        }

        protected override void SubCollectionAdd(int key, StageChargeWaveData value)
        {
            base.SubCollectionAdd(key, value);

            _stageDict[value.StageId] = value;
        }
    }
}
