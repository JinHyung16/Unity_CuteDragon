using Game.Core;
using Game.DataLoader;

namespace Game.System
{
    public static class ExclusiveWeapons
    {
        public static ExclusiveWeaponData Of(int elpisId)
        {
            return GameRoot.Instance.ExclusiveWeaponDataContainer.ByElpis(elpisId);
        }

        public static AugmentKindType SkillOf(int elpisId)
        {
            var weapon = Of(elpisId);
            var augment = weapon != null ? GameRoot.Instance.AugmentDataContainer.BySkill(weapon.SkillId) : null;
            return augment != null ? augment.AugmentKindType : AugmentKindType.None;
        }

        public static int ElpisOf(AugmentKindType kindType)
        {
            var augment = GameRoot.Instance.AugmentDataContainer.Get(kindType);
            var weapon = augment != null && augment.SkillId != 0
                ? GameRoot.Instance.ExclusiveWeaponDataContainer.BySkill(augment.SkillId)
                : null;
            return weapon != null ? weapon.ElpisId : 0;
        }

        public static bool IsExclusive(AugmentKindType kindType)
        {
            var augment = GameRoot.Instance.AugmentDataContainer.Get(kindType);
            return augment != null && augment.Skill != null && augment.Skill.SkillGradeType == SkillGradeType.Exclusive;
        }
    }
}
