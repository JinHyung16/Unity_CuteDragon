using System.Collections.Generic;
using Game.Utility;

namespace Game.DataLoader
{
    public class DifficultyBackgroundDataContainer : DifficultyBackgroundDataDictionaryContainer
    {
        private Dictionary<StageLevelType, DifficultyBackgroundData> _stageLevelTypeDict;

        public DifficultyBackgroundData Get(StageLevelType stageLevel)
        {
            DifficultyBackgroundData value = null;
            if (_stageLevelTypeDict != null)
            {
                _stageLevelTypeDict.TryGetValue(stageLevel, out value);
            }
            if (value == null)
            {
                Log.Assert(false, $"[{Name}] '{stageLevel}' 행이 없다");
            }
            return value;
        }

        public override void Clear()
        {
            _stageLevelTypeDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _stageLevelTypeDict = new Dictionary<StageLevelType, DifficultyBackgroundData>(count);
        }

        protected override void SubCollectionAdd(int key, DifficultyBackgroundData value)
        {
            base.SubCollectionAdd(key, value);

            _stageLevelTypeDict.Add(value.StageLevelType, value);
        }
    }
}
