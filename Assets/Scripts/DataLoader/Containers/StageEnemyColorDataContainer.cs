using System.Collections.Generic;

namespace Game.DataLoader
{
    public class StageEnemyColorDataContainer : StageEnemyColorDataDictionaryContainer
    {
        private Dictionary<int, List<StageEnemyColorData>> _stageDict;

        public List<StageEnemyColorData> OfStage(int stageId)
        {
            return _stageDict != null && _stageDict.TryGetValue(stageId, out var rows) ? rows : null;
        }

        public override void Clear()
        {
            _stageDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);
            _stageDict = new Dictionary<int, List<StageEnemyColorData>>(count);
        }

        protected override void SubCollectionAdd(int key, StageEnemyColorData value)
        {
            base.SubCollectionAdd(key, value);
            if (_stageDict.TryGetValue(value.StageId, out var rows) == false)
            {
                rows = new List<StageEnemyColorData>(4);
                _stageDict.Add(value.StageId, rows);
            }
            var at = rows.Count;
            while (at > 0 && rows[at - 1].Weight < value.Weight)
            {
                at--;
            }
            rows.Insert(at, value);
        }
    }
}
