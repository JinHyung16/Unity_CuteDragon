using System.Collections.Generic;
using Game.Utility;

namespace Game.DataLoader
{
    public class DifficultyDataContainer : DifficultyDataDictionaryContainer
    {
        private Dictionary<StageLevelType, DifficultyData> _stageLevelTypeDict;

        public DifficultyData Get(StageLevelType stageLevel)
        {
            DifficultyData value = null;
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

            _stageLevelTypeDict = new Dictionary<StageLevelType, DifficultyData>(count);
        }

        protected override void SubCollectionAdd(int key, DifficultyData value)
        {
            base.SubCollectionAdd(key, value);

            _stageLevelTypeDict.Add(value.StageLevelType, value);
        }
    }
}
