using System.Collections.Generic;

namespace Game.DataLoader
{
    public class SkillBreakthroughValueDataContainer : SkillBreakthroughValueDataDictionaryContainer
    {
        private static readonly List<SkillBreakthroughValueData> EmptyList = new List<SkillBreakthroughValueData>();

        private Dictionary<SkillBreakthroughType, List<SkillBreakthroughValueData>> _breakthroughTypeDict;

        public IReadOnlyList<SkillBreakthroughValueData> GetBreakthrough(SkillBreakthroughType breakthroughType)
        {
            return _breakthroughTypeDict.TryGetValue(breakthroughType, out var list) ? list : EmptyList;
        }

        public override void Clear()
        {
            _breakthroughTypeDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);
            _breakthroughTypeDict = new Dictionary<SkillBreakthroughType, List<SkillBreakthroughValueData>>(count);
        }

        protected override void SubCollectionAdd(int key, SkillBreakthroughValueData value)
        {
            base.SubCollectionAdd(key, value);
            if (_breakthroughTypeDict.TryGetValue(value.SkillBreakthroughType, out var list) == false)
            {
                list = new List<SkillBreakthroughValueData>(2);
                _breakthroughTypeDict.Add(value.SkillBreakthroughType, list);
            }
            list.Add(value);
        }
    }
}
