using System.Collections.Generic;
using System.Text;
using Game.Core;

namespace Game.DataLoader
{
    public class SkillModuleValueDataContainer : SkillModuleValueDataDictionaryContainer
    {
        private static readonly List<SkillModuleValueData> EmptyList = new List<SkillModuleValueData>();

        private Dictionary<int, List<SkillModuleValueData>> _moduleDict = new Dictionary<int, List<SkillModuleValueData>>();

        public IReadOnlyList<SkillModuleValueData> GetModule(int skillModuleId)
        {
            return _moduleDict.TryGetValue(skillModuleId, out var list) ? list : EmptyList;
        }

        public override void Clear()
        {
            _moduleDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);
            _moduleDict = new Dictionary<int, List<SkillModuleValueData>>(count);
        }

        protected override void SubCollectionAdd(int key, SkillModuleValueData value)
        {
            base.SubCollectionAdd(key, value);
            if (_moduleDict.TryGetValue(value.SkillModuleId, out var list) == false)
            {
                list = new List<SkillModuleValueData>(2);
                _moduleDict.Add(value.SkillModuleId, list);
            }
            list.Add(value);
        }

        public override bool Validate(out string errorMessage)
        {
            var sb = new StringBuilder();
            if (base.Validate(out var baseError) == false)
            {
                sb.AppendLine(baseError);
            }

            var modules = GameRoot.Instance.SkillModuleDataContainer;
            var values = AllValueList;
            for(int i = 0; i < values.Count; ++i)
            {
                var row = values[i];
                if (modules.ContainsKey(row.SkillModuleId) == false)
                {
                    sb.AppendLine($"{row.Id} 의 SkillModuleId {row.SkillModuleId} 가 붙는 동작 표에 없다");
                }
            }

            errorMessage = sb.ToString();
            return errorMessage.Length == 0;
        }
    }
}
