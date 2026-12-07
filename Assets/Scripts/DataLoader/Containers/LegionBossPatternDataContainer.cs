using System.Collections.Generic;
using Game.Utility;

namespace Game.DataLoader
{
    public class LegionBossPatternDataContainer : LegionBossPatternDataDictionaryContainer
    {
        private Dictionary<LegionBossPatternType, LegionBossPatternData> _patternTypeDict;

        public LegionBossPatternData Of(LegionBossPatternType type)
        {
            _patternTypeDict.TryGetValue(type, out var data);
            if (data == null)
            {
                Log.Assert(false, $"[{Name}] '{type}' 행이 없다");
            }
            return data;
        }

        public bool Has(LegionBossPatternType type)
        {
            return _patternTypeDict != null && _patternTypeDict.ContainsKey(type);
        }

        public override void Clear()
        {
            _patternTypeDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _patternTypeDict = new Dictionary<LegionBossPatternType, LegionBossPatternData>(count);
        }

        protected override void SubCollectionAdd(int key, LegionBossPatternData value)
        {
            base.SubCollectionAdd(key, value);

            _patternTypeDict[value.LegionBossPatternType] = value;
        }
    }
}
