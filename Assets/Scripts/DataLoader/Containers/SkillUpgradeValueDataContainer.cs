using System.Collections.Generic;
using System.Text;
using Game.Core;

namespace Game.DataLoader
{
    public class SkillUpgradeValueDataContainer : SkillUpgradeValueDataDictionaryContainer
    {
        private static readonly List<SkillUpgradeValueData> EmptyList = new List<SkillUpgradeValueData>();

        private Dictionary<int, List<SkillUpgradeValueData>> _upgradeDict;

        public IReadOnlyList<SkillUpgradeValueData> GetUpgrade(int skillUpgradeId)
        {
            return _upgradeDict.TryGetValue(skillUpgradeId, out var list) ? list : EmptyList;
        }

        public override void Clear()
        {
            _upgradeDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);
            _upgradeDict = new Dictionary<int, List<SkillUpgradeValueData>>(count);
        }

        protected override void SubCollectionAdd(int key, SkillUpgradeValueData value)
        {
            base.SubCollectionAdd(key, value);
            if (_upgradeDict.TryGetValue(value.SkillUpgradeId, out var list) == false)
            {
                list = new List<SkillUpgradeValueData>(2);
                _upgradeDict.Add(value.SkillUpgradeId, list);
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

            var upgrades = GameRoot.Instance.SkillUpgradeDataContainer;
            var values = AllValueList;
            for(int i = 0; i < values.Count; ++i)
            {
                var row = values[i];
                if (upgrades.ContainsKey(row.SkillUpgradeId) == false)
                {
                    sb.AppendLine($"{row.Id} 의 SkillUpgradeId {row.SkillUpgradeId} 가 스킬 강화 기본 증강에 없다");
                }
            }

            errorMessage = sb.ToString();
            return errorMessage.Length == 0;
        }
    }
}
