using System;
using Game.Core;

namespace Game.Combat
{
    public static class CombatSkillEffects
    {
        public static ColorType ColorOf(AugmentKindType kindType)
        {
            return GameRoot.Instance.AugmentDataContainer.Get(kindType).CardColorType;
        }

        public static void OnHit(CombatContext context, Enemy enemy, string source)
        {
            if (enemy.Dead || string.IsNullOrEmpty(source)
                || context.Augment.Skills.KeyEffectDict.TryGetValue(source, out var effect) == false)
            {
                return;
            }

            var slot = (int)effect.Kind;
            enemy.EnsureEffectSlots();
            var tick = GameRoot.Instance.SkillConfigDataContainer.Data.EffectTickSeconds;
            var last = enemy.EffectLastTArray[slot];
            if (context.Time >= last && context.Time - last < tick)
            {
                return;
            }
            enemy.EffectLastTArray[slot] = context.Time;
            Apply(context, enemy, effect, source);
        }

        public static void Apply(CombatContext context, Enemy enemy, SkillEffect effect, string source)
        {
            if (effect.BurnStack > 0)
            {
                SkillStatus.StackBurn(context, enemy, effect.BurnStack, source, effect.BurnScale);
            }
            else if (effect.BurnSeconds > 0f)
            {
                SkillStatus.Burn(context, enemy, source, effect.BurnScale);
            }
            if (effect.SlowSeconds > 0f && context.Rand01() < effect.SlowChance)
            {
                var slow = SkillStatus.Debuff(SkillEffectType.Slow);
                SkillStatus.Slow(context, enemy, Math.Max(effect.SlowSeconds, slow.Seconds), slow.SlowRatio);
            }
            if (effect.StunSeconds > 0f)
            {
                SkillStatus.Paralyze(context, enemy, effect.StunSeconds);
            }
        }
    }
}
