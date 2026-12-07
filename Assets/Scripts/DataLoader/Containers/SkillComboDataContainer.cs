using System.Collections.Generic;

namespace Game.DataLoader
{
    public class SkillComboDataContainer : SkillComboDataDictionaryContainer
    {
        private Dictionary<SkillBreakthroughType, SkillComboData> _breakthroughTypeDict = new Dictionary<SkillBreakthroughType, SkillComboData>();

        public SkillComboData Of(SkillBreakthroughType breakthroughType)
        {
            return _breakthroughTypeDict.TryGetValue(breakthroughType, out var value) ? value : null;
        }

        public override void Clear()
        {
            _breakthroughTypeDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);
            _breakthroughTypeDict = new Dictionary<SkillBreakthroughType, SkillComboData>(count);
        }

        protected override void SubCollectionAdd(int key, SkillComboData value)
        {
            base.SubCollectionAdd(key, value);
            _breakthroughTypeDict[value.SkillBreakthroughType] = value;
        }
    }
}
