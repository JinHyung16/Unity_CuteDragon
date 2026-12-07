using System.Collections.Generic;
using System.Text;
using Game.Core;

namespace Game.DataLoader
{
    public class SkillModuleDataContainer : SkillModuleDataDictionaryContainer
    {
        private static readonly List<SkillModuleData> EmptyList = new List<SkillModuleData>();

        private Dictionary<int, List<SkillModuleData>> _skillDict = new Dictionary<int, List<SkillModuleData>>();

        private Dictionary<SkillBreakthroughType, List<SkillModuleData>> _breakthroughTypeDict = new Dictionary<SkillBreakthroughType, List<SkillModuleData>>();

        public IReadOnlyList<SkillModuleData> GetSkill(int skillId)
        {
            return _skillDict.TryGetValue(skillId, out var list) ? list : EmptyList;
        }

        public IReadOnlyList<SkillModuleData> GetBreakthrough(SkillBreakthroughType breakthroughType)
        {
            return _breakthroughTypeDict.TryGetValue(breakthroughType, out var list) ? list : EmptyList;
        }

        public override void Clear()
        {
            _skillDict?.Clear();
            _breakthroughTypeDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);
            _skillDict = new Dictionary<int, List<SkillModuleData>>(count);
            _breakthroughTypeDict = new Dictionary<SkillBreakthroughType, List<SkillModuleData>>(count);
        }

        protected override void SubCollectionAdd(int key, SkillModuleData value)
        {
            base.SubCollectionAdd(key, value);
            if (value.SkillBreakthroughType != SkillBreakthroughType.None)
            {
                Add(_breakthroughTypeDict, value.SkillBreakthroughType, value);
                return;
            }
            Add(_skillDict, value.SkillId, value);
        }

        public override bool Validate(out string errorMessage)
        {
            var sb = new StringBuilder();
            if (base.Validate(out var baseError) == false)
            {
                sb.AppendLine(baseError);
            }

            var skills = GameRoot.Instance.SkillDataContainer;
            var values = AllValueList;
            for(int i = 0; i < values.Count; ++i)
            {
                var row = values[i];
                if (skills.ContainsKey(row.SkillId) == false)
                {
                    sb.AppendLine($"{row.Id} 의 SkillId {row.SkillId} 가 스킬 표에 없다");
                }
            }

            errorMessage = sb.ToString();
            return errorMessage.Length == 0;
        }

        private static void Add<TKey>(Dictionary<TKey, List<SkillModuleData>> map, TKey key, SkillModuleData value)
        {
            if (map.TryGetValue(key, out var list) == false)
            {
                list = new List<SkillModuleData>(2);
                map.Add(key, list);
            }
            list.Add(value);
        }
    }
}
