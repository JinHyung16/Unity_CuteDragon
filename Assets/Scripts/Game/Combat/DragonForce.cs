using Game.Core;

namespace Game.Combat
{
    public static class DragonForce
    {
        public static void Refresh(CombatContext context)
        {
            var state = context.Augment;
            state.ForceEvery = (int)CombatAugmentStats.Value(context, AugmentKindType.DragonForce, AugmentValueType.Count);
            state.ForceSeconds = CombatAugmentStats.Value(context, AugmentKindType.DragonForce, AugmentValueType.Seconds);
            state.ForceDamage = CombatAugmentStats.Value(context, AugmentKindType.DragonForce, AugmentValueType.DamageBonus);
            state.ForceHaste = CombatAugmentStats.Value(context, AugmentKindType.DragonForce, AugmentValueType.AttackSpeed);
        }

        public static void Hit(CombatContext context)
        {
            var state = context.Augment;
            if (state.ForceEvery <= 0)
            {
                return;
            }
            state.ForceHits++;
            if (state.ForceHits < state.ForceEvery)
            {
                return;
            }
            state.ForceHits = 0;
            state.ForceT = state.ForceSeconds;
            state.ForceOwner = new object();
        }

        public static void Tick(CombatContext context, float dt)
        {
            var state = context.Augment;
            if (state.ForceT <= 0f)
            {
                return;
            }
            state.ForceT -= dt;
            if (state.ForceT <= 0f)
            {
                return;
            }
            var pl = context.PlayerState;
            SkillEffects.HoldUltimate(context, state.ForceOwner, GameRoot.Instance.AugmentConfigDataContainer.Data.DragonForceVisualPath,
                GameRoot.Instance.ElementDataContainer.Get(pl.Element).DragonForceColorType, pl.X, pl.Y, SkillTargets.Forward, 0f, 0f, 1f);
        }

        public static float Damage(CombatContext context)
        {
            var state = context.Augment;
            return state.ForceT > 0f ? 1f + state.ForceDamage : 1f;
        }

        public static float Haste(CombatContext context)
        {
            var state = context.Augment;
            return state.ForceT > 0f ? state.ForceHaste : 0f;
        }
    }
}
