using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Combat
{
    public static class CombatHit
    {
        private const int IgnoreArmor = 999;
        private const float HitFlashGapSeconds = 0.25f;
        public static void DealTo(CombatContext context, DamageSystem damage, Enemy e, float dmg, string src)
        {
            if (e == null || e.Dead || e.Invuln || context.Over)
            {
                return;
            }
            
            damage.HurtEnemy(e, dmg, IgnoreArmor, src);
            Flash(context, e, SkillTargets.Forward);
            
            if (e.Hp <= 0f && e.Dead == false)
            {
                damage.KillEnemy(e);
            }
        }

        public static void Flash(CombatContext context, Enemy e, float angle, float x, float y, float gap = HitFlashGapSeconds)
        {
            if (context.Time - e.HitFlashT < gap)
            {
                return;
            }
            e.HitFlashT = context.Time;
            SkillEffects.Ultimate(context, GameRoot.Instance.CombatConfigDataContainer.Data.HitFlashVisualPath, ColorType.White, x, y, angle, 0f, false,
                GameRoot.Instance.CombatEnemyStyleDataContainer.Data.HitBurstSeconds);
        }

        public static void Flash(CombatContext context, Enemy e, float angle, float gap = HitFlashGapSeconds)
        {
            Flash(context, e, angle, e.X, e.Y, gap);
        }

        public static void DealOverTime(CombatContext context, DamageSystem damage, Enemy e, float dmg, string src)
        {
            if (e == null || e.Dead || e.Invuln || context.Over)
            {
                return;
            }

            damage.HurtEnemyOverTime(e, dmg, IgnoreArmor, src);

            if (e.Hp <= 0f && e.Dead == false)
            {
                damage.KillEnemy(e);
            }
        }

        private static bool UsesPity(AugmentKindType kind)
        {
            return kind == AugmentKindType.Lightning || kind == AugmentKindType.ApprovalStamp;
        }

        private static bool RollPity(CombatContext context, string source, double chance)
        {
            var misses = context.Augment.Skills.CritMissDict;
            misses.TryGetValue(source, out var miss);
            var step = PityStep(chance);
            if (context.Rand01() < Math.Min(1.0, step * (miss + 1)))
            {
                misses[source] = 0;
                return true;
            }
            misses[source] = miss + 1;
            return false;
        }

        private static double PityStep(double chance)
        {
            if (chance >= 1.0)
            {
                return 1.0;
            }
            double lo = 0.0, hi = chance;
            for(int i = 0; i < 24; ++i)
            {
                var mid = (lo + hi) * 0.5;
                double survive = 1.0, trials = 1.0;
                for(int n = 1; n * mid < 1.0; ++n)
                {
                    survive *= 1.0 - n * mid;
                    trials += survive;
                }
                if (1.0 / trials < chance)
                {
                    lo = mid;
                }
                else
                {
                    hi = mid;
                }
            }
            return (lo + hi) * 0.5;
        }

        public static bool RollCritical(CombatContext context, ref float dmg, string source = null, Enemy target = null,
            float extra = 0f)
        {
            var s = context.Stats;
            var skill = CombatSkills.BySource(context, source);
            var chance = s.CriticalChance + (skill != null ? skill.CriticalChance : 0f)
                + CoreSetEffects.CriticalBonus(context, target) + extra;
            if (chance <= 0.0)
            {
                return false;
            }
            var hit = skill != null && UsesPity(skill.Card)
                ? RollPity(context, skill.Source, chance)
                : context.Rand01() < chance;
            if (hit == false)
            {
                return false;
            }
            dmg *= (float)s.CriticalMultiplier + (skill != null ? skill.CriticalDamage : 0f);
            return true;
        }

        public static void Strike(CombatContext context, DamageSystem damage, Enemy e, float dmg, string src)
        {
            if (e == null || e.Dead || e.Invuln || context.Over)
            {
                return;
            }

            var crit = RollCritical(context, ref dmg, src, e);
            damage.HurtEnemy(e, dmg, IgnoreArmor, src, crit, true);
            Flash(context, e, SkillTargets.Forward);

            if (e.Hp <= 0f && e.Dead == false)
            {
                damage.KillEnemy(e);
            }
        }

        public static void DoChain(CombatContext context, DamageSystem damage, float fromX, float fromY,
            float dmg, int jumps, HashSet<int> hitSet, string src)
        {
            var combatConfigData = GameRoot.Instance.CombatConfigDataContainer.Data;
            var lx = fromX;
            var ly = fromY;
            var rangeSq = combatConfigData.ChainRange * combatConfigData.ChainRange;

            for(int j = 0; j < jumps; ++j)
            {
                Enemy best = null;
                var bd = rangeSq;
                var enemies = context.EnemyList;
                for(int k = 0; k < enemies.Count; ++k)
                {
                    var e = enemies[k];
                    if (e.Invuln || e.Dead || hitSet.Contains(e.Id))
                    {
                        continue;
                    }
                    var dx = e.X - lx;
                    var dy = e.Y - ly;
                    var d = dx * dx + dy * dy;
                    if (d < bd)
                    {
                        bd = d;
                        best = e;
                    }
                }
                if (best == null)
                {
                    return;
                }

                hitSet.Add(best.Id);
                lx = best.X;
                ly = best.Y;
                Strike(context, damage, best, dmg, src);
            }
        }

        public static void ApplyBurn(Enemy e, float duration, float dps, string src)
        {
            if (e == null)
            {
                return;
            }
            if (e.Burn <= 0f)
            {
                e.BurnStacks = 1;
            }
            if (e.Burn < duration)
            {
                e.Burn = duration;
            }
            if (e.BurnDamagePerSecond < dps)
            {
                e.BurnDamagePerSecond = dps;
                e.BurnSource = src;
            }
        }

        public static float Tick(ref float tickT, float dt, SkillEffectType effectType, float perSecond)
        {
            var seconds = SkillStatus.Debuff(effectType).TickSeconds;
            tickT += dt;
            if (tickT < seconds)
            {
                return 0f;
            }
            tickT -= seconds;
            return perSecond * seconds;
        }

        public static void TickBurn(CombatContext context, DamageSystem damage, float dt)
        {
            for(int i = context.EnemyList.Count - 1; i >= 0; --i)
            {
                if (i >= context.EnemyList.Count)
                {
                    continue;
                }
                var e = context.EnemyList[i];
                if (e.Burn <= 0f)
                {
                    continue;
                }

                e.Burn -= dt;
                var tick = Tick(ref e.BurnTickT, dt, SkillEffectType.Burn, e.BurnDamagePerSecond);
                if (e.Burn <= 0f)
                {
                    e.BurnStacks = 0;
                    e.BurnTickT = 0f;
                }
                if (tick <= 0f || e.Dead || e.Invuln || context.Over)
                {
                    continue;
                }
                context.DamageLog.Tally(e.BurnSource, "BurnTicks", 1.0);
                context.DamageLog.Tally(e.BurnSource, "BurnStacksSum", e.BurnStacks);
                damage.HurtEnemyByBurn(e, tick, e.BurnSource);
                if (e.Hp <= 0f && e.Dead == false)
                {
                    damage.KillEnemy(e);
                }
            }
        }
    }
}
