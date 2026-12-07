using System.Collections.Generic;

namespace Game.DataLoader
{
    public class CombatSkillDataContainer : CombatSkillDataDictionaryContainer
    {
        private Dictionary<CombatSkillType, CombatSkillData> _skillTypeFirstDict;

        public CombatSkillData GetByType(CombatSkillType skillType)
        {
            return _skillTypeFirstDict.TryGetValue(skillType, out var value) ? value : null;
        }

        public override void Clear()
        {
            _skillTypeFirstDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);
            _skillTypeFirstDict = new Dictionary<CombatSkillType, CombatSkillData>(4);
        }

        protected override void SubCollectionAdd(int key, CombatSkillData value)
        {
            base.SubCollectionAdd(key, value);
            if (_skillTypeFirstDict.ContainsKey(value.CombatSkillType) == false)
            {
                _skillTypeFirstDict[value.CombatSkillType] = value;
            }
        }
    }
}
