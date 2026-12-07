using System.Collections.Generic;

namespace Game.DataLoader
{
    public class ExclusiveWeaponDataContainer : ExclusiveWeaponDataDictionaryContainer
    {
        private Dictionary<int, ExclusiveWeaponData> _elpisDict;

        private Dictionary<int, ExclusiveWeaponData> _skillDict;

        public ExclusiveWeaponData ByElpis(int elpisId)
        {
            _elpisDict.TryGetValue(elpisId, out var value);
            return value;
        }

        public ExclusiveWeaponData BySkill(int skillId)
        {
            _skillDict.TryGetValue(skillId, out var value);
            return value;
        }

        public override void Clear()
        {
            _elpisDict?.Clear();
            _skillDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);
            _elpisDict = new Dictionary<int, ExclusiveWeaponData>(count);
            _skillDict = new Dictionary<int, ExclusiveWeaponData>(count);
        }

        protected override void SubCollectionAdd(int key, ExclusiveWeaponData value)
        {
            base.SubCollectionAdd(key, value);
            _elpisDict.Add(value.ElpisId, value);
            _skillDict.Add(value.SkillId, value);
        }
    }
}
