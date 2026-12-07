using System.Collections.Generic;

namespace Game.DataLoader
{
    public class EnemyImmunityDataContainer : EnemyImmunityDataDictionaryContainer
    {
        private HashSet<(EnemyType, SkillEffectType)> _immuneSet;

        public bool Has(EnemyType enemyType, SkillEffectType skillEffectType)
        {
            return _immuneSet != null && _immuneSet.Contains((enemyType, skillEffectType));
        }

        public override bool Validate(out string errorMessage)
        {
            errorMessage = null;
            return true;
        }

        public override void Clear()
        {
            _immuneSet?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _immuneSet = new HashSet<(EnemyType, SkillEffectType)>();
        }

        protected override void SubCollectionAdd(int key, EnemyImmunityData value)
        {
            base.SubCollectionAdd(key, value);

            _immuneSet.Add((value.EnemyType, value.SkillEffectType));
        }
    }
}
