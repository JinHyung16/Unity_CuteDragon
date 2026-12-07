using System.Collections.Generic;

namespace Game.DataLoader
{
    public class SkillBreakthroughDataContainer : SkillBreakthroughDataDictionaryContainer
    {
        private const int UniqueStep = 3;

        private static readonly List<SkillBreakthroughData> EmptyList = new List<SkillBreakthroughData>();

        private Dictionary<AugmentKindType, List<SkillBreakthroughData>> _skillDict;

        private Dictionary<AugmentKindType, SkillBreakthroughData> _skillUniqueDict;

        public IReadOnlyList<SkillBreakthroughData> GetSkill(AugmentKindType kindType)
        {
            return _skillDict.TryGetValue(kindType, out var list) ? list : EmptyList;
        }

        public SkillBreakthroughData UniqueOf(AugmentKindType kindType)
        {
            return _skillUniqueDict.TryGetValue(kindType, out var value) ? value : null;
        }

        public override void Clear()
        {
            _skillDict?.Clear();
            _skillUniqueDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);
            _skillDict = new Dictionary<AugmentKindType, List<SkillBreakthroughData>>(count);
            _skillUniqueDict = new Dictionary<AugmentKindType, SkillBreakthroughData>(count);
        }

        protected override void SubCollectionAdd(int key, SkillBreakthroughData value)
        {
            base.SubCollectionAdd(key, value);
            if (value.BreakthroughStep == UniqueStep && value.UnlockLevel > 0)
            {
                _skillUniqueDict[value.AugmentKindType] = value;
            }
            if (_skillDict.TryGetValue(value.AugmentKindType, out var list) == false)
            {
                list = new List<SkillBreakthroughData>(9);
                _skillDict.Add(value.AugmentKindType, list);
            }
            list.Add(value);
        }
    }
}
