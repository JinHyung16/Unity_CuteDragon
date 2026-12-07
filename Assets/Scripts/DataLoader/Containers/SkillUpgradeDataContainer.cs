using System.Collections.Generic;

namespace Game.DataLoader
{
    public class SkillUpgradeDataContainer : SkillUpgradeDataDictionaryContainer
    {
        private static readonly List<SkillUpgradeData> EmptyList = new List<SkillUpgradeData>();

        private Dictionary<AugmentKindType, List<SkillUpgradeData>> _skillDict;

        public IReadOnlyList<SkillUpgradeData> GetSkill(AugmentKindType kindType)
        {
            return _skillDict.TryGetValue(kindType, out var list) ? list : EmptyList;
        }

        public override void Clear()
        {
            _skillDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);
            _skillDict = new Dictionary<AugmentKindType, List<SkillUpgradeData>>(count);
        }

        protected override void SubCollectionAdd(int key, SkillUpgradeData value)
        {
            base.SubCollectionAdd(key, value);
            if (_skillDict.TryGetValue(value.AugmentKindType, out var list) == false)
            {
                list = new List<SkillUpgradeData>(3);
                _skillDict.Add(value.AugmentKindType, list);
            }
            list.Add(value);
        }
    }
}
