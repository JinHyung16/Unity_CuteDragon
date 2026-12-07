using System;
using Game.Core;

namespace Game.Combat
{
    public static class SkillStatus
    {
        public static SkillShot Cause;

        public static bool Immune(CombatContext context, Enemy e, SkillEffectType effectType)
        {
            if (GameRoot.Instance.EnemyImmunityDataContainer.Has(e.Type, effectType) == false)
            {
                return false;
            }
            DamageTexts.AddImmune(context, e, effectType);
            return true;
        }

        public static float AttackScale(Enemy e)
        {
            if (e == null)
            {
                return 1f;
            }
            return (e.PoisonT > 0f ? 1f - e.AttackReduction : 1f) * e.ColorDamageMul;
        }

        public static float ShotScale(Enemy e)
        {
            if (e == null)
            {
                return 1f;
            }
            return (e.PoisonT > 0f ? 1f - e.AttackReduction : 1f) * e.ColorDamageMul;
        }

        public static float AttackSpeedScale(Enemy e)
        {
            if (e == null)
            {
                return 1f;
            }
            if (Stopped(e))
            {
                return 0f;
            }
            return e.SlowT > 0f ? e.SlowFactor : 1f;
        }

        public static bool Stopped(Enemy e)
        {
            return e.StunT > 0f;
        }

        public static bool Has(Enemy e, SkillEffectType effectType)
        {
            switch (effectType)
            {
                case SkillEffectType.Burn:
                    return e.Burn > 0f;
                case SkillEffectType.Stun:
                    return e.StunT > 0f && e.FreezeT <= 0f;
                case SkillEffectType.Slow:
                    return e.SlowT > 0f;
                case SkillEffectType.Freeze:
                    return e.FreezeT > 0f;
                case SkillEffectType.Wet:
                    return e.WetT > 0f;
                case SkillEffectType.Poison:
                    return e.PoisonT > 0f;
                default:
                    return true;
            }
        }

        public static DataLoader.DebuffData Debuff(SkillEffectType effectType)
        {
            return GameRoot.Instance.DebuffDataContainer.Get(effectType);
        }

        public static void Burn(CombatContext context, Enemy e, string source, float damageScale = 1f)
        {
            var debuff = Debuff(SkillEffectType.Burn);
            Burn(context, e, debuff.Seconds, CombatSkills.Unit(context) * debuff.DamagePerSecondRatio * damageScale, source);
        }

        public static void StackBurn(CombatContext context, Enemy e, int stacks, string source, float damageScale = 1f)
        {
            if (Immune(context, e, SkillEffectType.Burn))
            {
                return;
            }
            var debuff = Debuff(SkillEffectType.Burn);
            var add = stacks;
            if (e.Burn <= 0f)
            {
                Burn(context, e, source, damageScale);
                add--;
            }
            else
            {
                CombatHit.ApplyBurn(e, debuff.Seconds, 0f, source);
            }
            for(int i = 0; i < add && e.BurnStacks < debuff.MaxStacks; ++i)
            {
                CombatHit.ApplyBurn(e, debuff.Seconds, 0f, source);
                e.BurnDamagePerSecond += CombatSkills.Unit(context) * debuff.DamagePerSecondRatio * damageScale;
                e.BurnStacks++;
            }
        }

        public static void PaceBurn(CombatContext context, Enemy e, int stacks, string source, float damageScale = 1f)
        {
            if (context.Time - e.BurnStackT < GameRoot.Instance.SkillConfigDataContainer.Data.EffectTickSeconds)
            {
                return;
            }
            e.BurnStackT = context.Time;
            StackBurn(context, e, stacks, source, damageScale);
        }

        public static void Paralyze(CombatContext context, Enemy e)
        {
            Paralyze(context, e, Debuff(SkillEffectType.Stun).Seconds);
        }

        public static void Slow(CombatContext context, Enemy e, float extraSeconds = 0f)
        {
            var debuff = Debuff(SkillEffectType.Slow);
            Slow(context, e, debuff.Seconds + extraSeconds, debuff.SlowRatio);
        }

        public static void Poison(CombatContext context, Enemy e, float seconds = 0f)
        {
            if (Immune(context, e, SkillEffectType.Poison))
            {
                return;
            }
            var debuff = Debuff(SkillEffectType.Poison);
            e.PoisonT = Math.Max(e.PoisonT, seconds > 0f ? seconds : debuff.Seconds);
            e.PoisonDamagePerSecond = Math.Max(e.PoisonDamagePerSecond,
                CombatSkills.Unit(context) * debuff.DamagePerSecondRatio);
            e.AttackReduction = Math.Max(e.AttackReduction, debuff.AttackReductionRatio);
            Applied(context, e, SkillEffectType.Poison);
        }

        public static void Burn(CombatContext context, Enemy e, float seconds, float damagePerSecond, string source)
        {
            if (seconds <= 0f || Immune(context, e, SkillEffectType.Burn))
            {
                return;
            }
            CombatHit.ApplyBurn(e, seconds, damagePerSecond, source);
            Applied(context, e, SkillEffectType.Burn);
        }

        public static void Paralyze(CombatContext context, Enemy e, float seconds)
        {
            if (seconds <= 0f || Immune(context, e, SkillEffectType.Stun))
            {
                return;
            }
            var repeat = GameRoot.Instance.SkillConfigDataContainer.Data.StunRepeatSeconds;
            if (context.Time < e.StunReadyT && context.Time >= e.StunReadyT - repeat)
            {
                return;
            }
            e.StunReadyT = context.Time + repeat;
            if (Halt(e, seconds) == false)
            {
                return;
            }
            Applied(context, e, SkillEffectType.Stun);
            if (e.WetT > 0f)
            {
                SpreadShock(context, e, seconds);
            }
        }

        private static void SpreadShock(CombatContext context, Enemy from, float seconds)
        {
            var radius = GameRoot.Instance.SkillConfigDataContainer.Data.WetSpreadRadius;
            var enemies = context.EnemyList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                var e = enemies[i];
                if (e == from || e.WetT <= 0f || CombatCollision.Hittable(e) == false
                    || CombatCollision.Circle(from.X, from.Y, radius, e.X, e.Y, e.R) == false)
                {
                    continue;
                }
                Paralyze(context, e, seconds);
            }
        }

        public static void Freeze(CombatContext context, Enemy e, float seconds)
        {
            if (seconds <= 0f || Immune(context, e, SkillEffectType.Freeze))
            {
                return;
            }
            var repeat = GameRoot.Instance.SkillConfigDataContainer.Data.StunRepeatSeconds;
            if (context.Time < e.FreezeReadyT && context.Time >= e.FreezeReadyT - repeat)
            {
                return;
            }
            e.FreezeReadyT = context.Time + repeat;
            e.FreezeT = Math.Max(e.FreezeT, seconds);
            Halt(e, seconds);
            Applied(context, e, SkillEffectType.Freeze);
        }

        public static bool Halt(Enemy e, float seconds)
        {
            if (seconds <= 0f)
            {
                return false;
            }
            e.StunT = Math.Max(e.StunT, seconds);
            return true;
        }

        public static void Slow(CombatContext context, Enemy e, float seconds, float ratio)
        {
            if (Immune(context, e, SkillEffectType.Slow) == false && Chill(e, seconds, ratio))
            {
                Applied(context, e, SkillEffectType.Slow);
            }
        }

        public static void Hold(CombatContext context, Enemy e, float seconds, float ratio)
        {
            if (Immune(context, e, SkillEffectType.Slow) == false)
            {
                Chill(e, seconds, ratio);
            }
        }

        private static bool Chill(Enemy e, float seconds, float ratio)
        {
            if (seconds <= 0f || ratio <= 0f)
            {
                return false;
            }
            var factor = 1f - ratio;
            e.SlowFactor = e.SlowT > 0f ? Math.Min(e.SlowFactor, factor) : factor;
            e.SlowT = Math.Max(e.SlowT, seconds);
            return true;
        }

        public static void Wet(CombatContext context, Enemy e, float seconds)
        {
            if (seconds <= 0f || Immune(context, e, SkillEffectType.Wet))
            {
                return;
            }
            e.WetT = Math.Max(e.WetT, seconds);
            Applied(context, e, SkillEffectType.Wet);
        }

        public static void Tick(CombatContext context, float dt)
        {
            var enemies = context.EnemyList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                var e = enemies[i];
                if (e.FreezeT > 0f)
                {
                    e.FreezeT -= dt;
                    if (e.FreezeT <= 0f && e.FreezeModule != null)
                    {
                        SkillEffects.Moment(context, e.FreezeModule, e.X, e.Y, e.R);
                        e.FreezeModule = null;
                    }
                }
                if (e.WetT > 0f)
                {
                    e.WetT -= dt;
                }
                if (e.WeakenT > 0f)
                {
                    e.WeakenT -= dt;
                    if (e.WeakenT <= 0f)
                    {
                        e.WeakenRatio = 0f;
                        e.WeakenStacks = 0;
                    }
                }
                if (e.BeamHeatT > 0f)
                {
                    e.BeamHeatT -= dt;
                    if (e.BeamHeatT <= 0f)
                    {
                        e.BeamHeat = 0f;
                    }
                }
            }
        }

        public static void SlowAround(CombatContext context, float x, float y, float radius, float seconds, float ratio)
        {
            var enemies = context.EnemyList;
            for(int k = 0; k < enemies.Count; ++k)
            {
                var e = enemies[k];
                if (CombatCollision.Hittable(e) && CombatCollision.Circle(x, y, radius, e.X, e.Y, e.R))
                {
                    Slow(context, e, seconds, ratio);
                }
            }
        }

        public static void Weaken(Enemy e, SkillValues values)
        {
            var cap = (int)values.Or(AugmentValueType.StackCap, 1f);
            e.WeakenStacks = e.WeakenT > 0f ? Math.Min(cap, e.WeakenStacks + 1) : 1;
            e.WeakenRatio = values.Get(AugmentValueType.DamageTaken) * e.WeakenStacks;
            e.WeakenT = values.Get(AugmentValueType.HoldSeconds);
        }

        public static void Bind(Enemy e, float seconds)
        {
            if (e.Type == EnemyType.Boss || e.LegionBoss != null)
            {
                return;
            }
            e.BindT = Math.Max(e.BindT, seconds);
        }

        public static void Apply(CombatContext context, Enemy e, SkillEffectType effectType, SkillValues values)
        {
            switch (effectType)
            {
                case SkillEffectType.Stun:
                    if (values.Has(AugmentValueType.StunSeconds))
                    {
                        Paralyze(context, e, values.Get(AugmentValueType.StunSeconds));
                        break;
                    }
                    Paralyze(context, e);
                    break;
                case SkillEffectType.Freeze:
                    Freeze(context, e, values.Get(AugmentValueType.FreezeSeconds));
                    break;
                case SkillEffectType.Slow:
                    if (values.Has(AugmentValueType.Slow) && values.Has(AugmentValueType.SlowSeconds))
                    {
                        Slow(context, e, values.Get(AugmentValueType.SlowSeconds), values.Get(AugmentValueType.Slow));
                        break;
                    }
                    Slow(context, e);
                    break;
                case SkillEffectType.Wet:
                    Wet(context, e, values.Get(AugmentValueType.Seconds));
                    break;
                case SkillEffectType.Poison:
                    Poison(context, e, values.Get(AugmentValueType.Seconds));
                    break;
            }
        }

        private static void Applied(CombatContext context, Enemy e, SkillEffectType effectType)
        {
            if (e.Dead || (Cause != null && Cause.Via != null
                    && Cause.Via.Data.SkillTriggerType == SkillTriggerType.EffectApplied))
            {
                return;
            }
            SkillTriggers.QueueApplied(context, e, effectType);
        }
    }
}
