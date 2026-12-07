using System;
using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using Game.System;

namespace Game.Combat
{
    public class CoreSetState
    {
        public float CloseDamage;
        public float CloseCritical;
        public float CloseRange;
        public float CrowdCooldown;
        public float CrowdCount;
        public float HitShield;
        public float HitShieldSeconds;
        public float HitLightning;
        public float LightningCooldown;
        public float LowHealthHeal;
        public float LowHealthFraction;
        public float GoldenSlimeChance;
        public float ResetChance;
        public float ResetEmpower;
        public bool BossKillReset;
        public string LightningSource;
        public float ShieldT;
        public float LightningT;
        public float ResetFxT;
        public string ResetFxPath;
        public readonly List<double> HealIntervalList = new List<double>(2);
        public readonly List<double> GoldIntervalList = new List<double>(2);
        public readonly List<double> HealTimerList = new List<double>(2);
        public readonly List<double> GoldTimerList = new List<double>(2);
    }

    public static class CoreSetEffects
    {
        private const float Percent = 0.01f;

        public static void Begin(CombatContext context)
        {
            var state = context.CoreSet;
            if (context.Sandbox)
            {
                return;
            }
            var equipment = GameManager.Instance.EquipmentMgr;
            state.CloseDamage = (float)equipment.SetSum(CoreEffectType.AssaultCloseDamage) * Percent;
            state.CloseCritical = (float)equipment.SetSum(CoreEffectType.AssaultCloseCritical) * Percent;
            state.CloseRange = EquipmentManager.SetParameter(CoreEffectType.AssaultCloseDamage);
            state.CrowdCooldown = Math.Min(0.9f, (float)equipment.SetSum(CoreEffectType.AssaultCrowdCooldown) * Percent);
            state.CrowdCount = EquipmentManager.SetParameter(CoreEffectType.AssaultCrowdCooldown);
            state.HitShield = Math.Min(0.9f, (float)equipment.SetSum(CoreEffectType.EnduranceHitShield) * Percent);
            state.HitShieldSeconds = EquipmentManager.SetParameter(CoreEffectType.EnduranceHitShield);
            state.HitLightning = (float)equipment.SetSum(CoreEffectType.EnduranceHitLightning) * Percent;
            state.LightningCooldown = EquipmentManager.SetParameter(CoreEffectType.EnduranceHitLightning);
            state.LowHealthHeal = (float)equipment.SetSum(CoreEffectType.EnduranceLowHealthHeal) * Percent;
            state.LowHealthFraction = EquipmentManager.SetParameter(CoreEffectType.EnduranceLowHealthHeal);
            state.GoldenSlimeChance = (float)equipment.SetSum(CoreEffectType.SupplyGoldenSlimeChance) * Percent;
            state.ResetChance = (float)equipment.SetSum(CoreEffectType.HasteCooldownReset) * Percent;
            state.ResetEmpower = (float)equipment.SetSum(CoreEffectType.HasteResetEmpower) * Percent;
            state.BossKillReset = equipment.SetSum(CoreEffectType.HasteBossKillReset) > 0d;
            var endurance = GameRoot.Instance.CoreSetDataContainer.GetBySet(CoreSetType.Endurance);
            state.LightningSource = endurance != null ? endurance.Name : string.Empty;
            equipment.SetSums(CoreEffectType.SupplyHealingCoreDrop, state.HealIntervalList);
            equipment.SetSums(CoreEffectType.SupplyGoldPouchDrop, state.GoldIntervalList);
            Fill(state.HealTimerList, state.HealIntervalList);
            Fill(state.GoldTimerList, state.GoldIntervalList);
        }

        public static void Tick(CombatContext context, float dt)
        {
            var state = context.CoreSet;
            state.ShieldT -= dt;
            state.LightningT -= dt;
            state.ResetFxT -= dt;
            var p = context.PlayerState;
            if (state.ResetFxT > 0f && context.Over == false)
            {
                SkillEffects.HoldUltimate(context, state.ResetFxPath, state.ResetFxPath, ColorType.SkillBlue,
                    p.X, p.Y, 0f, 0f, 0f, 1f);
            }
            if (state.ShieldT > 0f && context.Over == false)
            {
                SkillEffects.HoldUltimate(context, state, VisualOf(CoreEffectType.EnduranceHitShield), ColorType.SkillSky,
                    p.X, p.Y, 0f, 0f, 0f, 1f);
            }
            if (state.CloseDamage > 0f && context.Over == false && Close(context))
            {
                var assault = VisualOf(CoreEffectType.AssaultCloseDamage);
                var shots = context.ProjectileList;
                for(int i = 0; i < shots.Count; ++i)
                {
                    var pr = shots[i];
                    if (pr.Removed || pr.Shot != null || pr.Drone)
                    {
                        continue;
                    }
                    SkillEffects.HoldUltimate(context, pr, assault, ColorType.SkillOrange, pr.X, pr.Y,
                        (float)Math.Atan2(pr.Vy, pr.Vx), pr.R, 0f, 1f);
                }
            }
            p.HealBonus = state.LowHealthHeal > 0f && p.Hp < p.MaxHp * state.LowHealthFraction ? state.LowHealthHeal : 0f;
            if (context.Field.On == false || context.Over)
            {
                return;
            }
            Drop(context, state.HealTimerList, state.HealIntervalList, ArenaPickupType.HealingCore, dt);
            Drop(context, state.GoldTimerList, state.GoldIntervalList, ArenaPickupType.Gold, dt);
        }

        private static string VisualOf(CoreEffectType effectType)
        {
            return RowOf(effectType)?.VisualPath;
        }

        private static CoreSetEffectData RowOf(CoreEffectType effectType)
        {
            var rows = GameRoot.Instance.CoreSetEffectDataContainer.AllValueList;
            for(int i = 0; i < rows.Count; ++i)
            {
                if (rows[i].CoreEffectType == effectType && string.IsNullOrEmpty(rows[i].VisualPath) == false)
                {
                    return rows[i];
                }
            }
            return null;
        }

        public static float DamageScale(CombatContext context, Enemy enemy)
        {
            var state = context.CoreSet;
            return state.CloseDamage > 0f ? 1f + state.CloseDamage * Closeness(context, enemy) : 1f;
        }

        public static float CriticalBonus(CombatContext context, Enemy enemy)
        {
            var state = context.CoreSet;
            return state.CloseCritical > 0f && enemy != null ? state.CloseCritical * Closeness(context, enemy) : 0f;
        }

        public static float CooldownSpeed(CombatContext context)
        {
            var state = context.CoreSet;
            return state.CrowdCooldown > 0f && context.EnemyList.Count >= state.CrowdCount ? 1f / (1f - state.CrowdCooldown) : 1f;
        }

        public static float IncomingScale(CombatContext context)
        {
            var state = context.CoreSet;
            return state.ShieldT > 0f ? 1f - state.HitShield : 1f;
        }

        public static void OnPlayerHit(CombatContext context, DamageSystem damage)
        {
            var state = context.CoreSet;
            if (state.HitShield > 0f)
            {
                state.ShieldT = state.HitShieldSeconds;
            }
            if (state.HitLightning <= 0f || state.LightningT > 0f)
            {
                return;
            }
            var target = Nearest(context);
            if (target == null)
            {
                return;
            }
            state.LightningT = state.LightningCooldown;
            damage.HurtEnemy(target, (float)context.Stats.BaseShotDamage * state.HitLightning, 999, state.LightningSource);
            SkillStatus.Apply(context, target, SkillEffectType.Stun, null);
            if (target.Hp <= 0f && target.Dead == false)
            {
                damage.KillEnemy(target);
            }
        }

        public static bool RollReset(CombatContext context, CombatSkill skill)
        {
            var state = context.CoreSet;
            if (skill.FromReset)
            {
                skill.FromReset = false;
                return false;
            }
            if (state.ResetChance <= 0f || skill.Values.Get(AugmentValueType.Interval) <= 0f || context.Rand01() >= state.ResetChance)
            {
                return false;
            }
            skill.Cooldown = 0f;
            skill.FromReset = true;
            PlayReset(context, CoreEffectType.HasteCooldownReset);
            return true;
        }

        public static float ResetDamageScale(CombatContext context, CombatSkill skill)
        {
            return skill.FromReset ? 1f + context.CoreSet.ResetEmpower : 1f;
        }

        public static void OnBossKilled(CombatContext context, Enemy enemy)
        {
            if (context.CoreSet.BossKillReset == false || (enemy.Elite == null && enemy.LegionBoss == null))
            {
                return;
            }
            var skills = context.Augment.Skills.List;
            for(int i = 0; i < skills.Count; ++i)
            {
                skills[i].Cooldown = 0f;
            }
            PlayReset(context, CoreEffectType.HasteBossKillReset);
        }

        private static void PlayReset(CombatContext context, CoreEffectType effectType)
        {
            var row = RowOf(effectType);
            if (row == null)
            {
                return;
            }
            var state = context.CoreSet;
            state.ResetFxPath = row.VisualPath;
            state.ResetFxT = row.VisualSeconds;
        }

        private static float Closeness(CombatContext context, Enemy enemy)
        {
            var range = context.CoreSet.CloseRange;
            if (range <= 0f)
            {
                return 0f;
            }
            var p = context.PlayerState;
            var dx = enemy.X - p.X;
            var dy = enemy.Y - p.Y;
            var distance = (float)Math.Sqrt(dx * dx + dy * dy) - enemy.R;
            return Math.Max(0f, 1f - distance / range);
        }

        private static bool Close(CombatContext context)
        {
            var enemies = context.EnemyList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                if (CombatCollision.Hittable(enemies[i]) && Closeness(context, enemies[i]) > 0f)
                {
                    return true;
                }
            }
            return false;
        }

        private static Enemy Nearest(CombatContext context)
        {
            var p = context.PlayerState;
            Enemy best = null;
            var bestSq = float.MaxValue;
            for(int i = 0; i < context.EnemyList.Count; ++i)
            {
                var e = context.EnemyList[i];
                if (CombatCollision.Hittable(e) == false)
                {
                    continue;
                }
                var dx = e.X - p.X;
                var dy = e.Y - p.Y;
                var sq = dx * dx + dy * dy;
                if (sq < bestSq)
                {
                    bestSq = sq;
                    best = e;
                }
            }
            return best;
        }

        private static void Fill(List<double> timers, List<double> intervals)
        {
            timers.Clear();
            for(int i = 0; i < intervals.Count; ++i)
            {
                timers.Add(intervals[i]);
            }
        }

        private static void Drop(CombatContext context, List<double> timers, List<double> intervals, ArenaPickupType kind, float dt)
        {
            for(int i = 0; i < timers.Count; ++i)
            {
                timers[i] -= dt;
                if (timers[i] > 0d || intervals[i] <= 0d)
                {
                    continue;
                }
                timers[i] += intervals[i];
                var p = context.PlayerState;
                FieldPickups.Spawn(context, p.X, FieldWorld.EnemyLineY(context), kind);
            }
        }
    }
}
