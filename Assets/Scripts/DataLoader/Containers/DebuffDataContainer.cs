using System.Collections.Generic;
using Game.Utility;

namespace Game.DataLoader
{
    public class DebuffDataContainer : DebuffDataDictionaryContainer
    {
        private Dictionary<SkillEffectType, DebuffData> _skillEffectTypeDict;

        public DebuffData Get(SkillEffectType skillEffectType)
        {
            DebuffData value = null;
            if (_skillEffectTypeDict != null)
            {
                _skillEffectTypeDict.TryGetValue(skillEffectType, out value);
            }
            if (value == null)
            {
                Log.Assert(false, $"[{Name}] '{skillEffectType}' 행이 없다");
            }
            return value;
        }

        public override void Clear()
        {
            _skillEffectTypeDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _skillEffectTypeDict = new Dictionary<SkillEffectType, DebuffData>(count);
        }

        protected override void SubCollectionAdd(int key, DebuffData value)
        {
            base.SubCollectionAdd(key, value);

            if (_skillEffectTypeDict.ContainsKey(value.SkillEffectType))
            {
                Log.Error($"[{Name}] SkillEffectType 이 겹친다: {value.SkillEffectType}");
                return;
            }
            _skillEffectTypeDict.Add(value.SkillEffectType, value);
        }
    }
}
