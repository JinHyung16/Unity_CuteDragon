using System.Collections.Generic;
using Game.Utility;

namespace Game.DataLoader
{
    public class EliteDivisionBossPatternDataContainer : EliteDivisionBossPatternDataDictionaryContainer
    {
        private Dictionary<ElitePatternType, EliteDivisionBossPatternData> _patternTypeDict;

        public EliteDivisionBossPatternData Of(ElitePatternType type)
        {
            _patternTypeDict.TryGetValue(type, out var data);
            if (data == null)
            {
                Log.Assert(false, $"[{Name}] '{type}' 행이 없다");
            }
            return data;
        }

        public override void Clear()
        {
            _patternTypeDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _patternTypeDict = new Dictionary<ElitePatternType, EliteDivisionBossPatternData>(count);
        }

        protected override void SubCollectionAdd(int key, EliteDivisionBossPatternData value)
        {
            base.SubCollectionAdd(key, value);

            _patternTypeDict[value.ElitePatternType] = value;
        }
    }
}
