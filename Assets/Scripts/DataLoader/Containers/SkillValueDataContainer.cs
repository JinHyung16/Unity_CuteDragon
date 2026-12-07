using System.Collections.Generic;
using System.Text;
using Game.Core;

namespace Game.DataLoader
{
    public class SkillValueDataContainer : SkillValueDataDictionaryContainer
    {
        private const int ValueTypeStride = 64;

        private static readonly List<SkillValueData> EmptyList = new List<SkillValueData>();

        private Dictionary<int, SkillValueData> _skillValueDict = new Dictionary<int, SkillValueData>();

        private Dictionary<int, List<SkillValueData>> _skillDict = new Dictionary<int, List<SkillValueData>>();

        public IReadOnlyList<SkillValueData> GetSkill(int skillId)
        {
            return _skillDict.TryGetValue(skillId, out var list) ? list : EmptyList;
        }

        public SkillValueData Get(int skillId, AugmentValueType valueType)
        {
            return _skillValueDict.TryGetValue(KeyOf(skillId, valueType), out var data) ? data : null;
        }

        public override void Clear()
        {
            _skillValueDict?.Clear();
            _skillDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);
            _skillValueDict = new Dictionary<int, SkillValueData>(count);
            _skillDict = new Dictionary<int, List<SkillValueData>>(count);
        }

        protected override void SubCollectionAdd(int key, SkillValueData data)
        {
            base.SubCollectionAdd(key, data);
            _skillValueDict[KeyOf(data.SkillId, data.AugmentValueType)] = data;
            if (_skillDict.TryGetValue(data.SkillId, out var list) == false)
            {
                list = new List<SkillValueData>(8);
                _skillDict.Add(data.SkillId, list);
            }
            list.Add(data);
        }

        public override bool Validate(out string errorMessage)
        {
            var sb = new StringBuilder();
            if (base.Validate(out var baseError) == false)
            {
                sb.AppendLine(baseError);
            }

            var skills = GameRoot.Instance.SkillDataContainer;
            var seen = new HashSet<int>();
            var values = AllValueList;
            for(int i = 0; i < values.Count; ++i)
            {
                var row = values[i];
                if (skills.ContainsKey(row.SkillId) == false)
                {
                    sb.AppendLine($"{row.Id} 의 SkillId {row.SkillId} 가 스킬 표에 없다");
                }
                if (seen.Add(KeyOf(row.SkillId, row.AugmentValueType)) == false)
                {
                    sb.AppendLine($"스킬 {row.SkillId} 의 {row.AugmentValueType} 가 두 줄이다");
                }
            }

            errorMessage = sb.ToString();
            return errorMessage.Length == 0;
        }

        private static int KeyOf(int skillId, AugmentValueType valueType)
        {
            return skillId * ValueTypeStride + (int)valueType;
        }
    }
}
