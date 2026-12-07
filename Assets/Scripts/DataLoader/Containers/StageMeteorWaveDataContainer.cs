using System.Collections.Generic;

namespace Game.DataLoader
{
    public class StageMeteorWaveDataContainer : StageMeteorWaveDataDictionaryContainer
    {
        private Dictionary<int, StageMeteorWaveData> _stageDict;

        public StageMeteorWaveData GetByStage(int stageId)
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

            _stageDict = new Dictionary<int, StageMeteorWaveData>(count);
        }

        protected override void SubCollectionAdd(int key, StageMeteorWaveData value)
        {
            base.SubCollectionAdd(key, value);

            _stageDict[value.StageId] = value;
        }
    }
}
