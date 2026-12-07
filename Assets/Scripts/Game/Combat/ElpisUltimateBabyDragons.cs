using System;
using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;

namespace Game.Combat
{
    public static class ElpisUltimateBabyDragons
    {
        private const float EnterStartYFraction = 1.12f;

        private const float ExitStartSpeed = 420f;

        private const float ExitOffscreenMargin = 260f;

        private const float ExitSideMargin = 320f;

        private const float MuzzleOffsetY = 46f;

        private const float AimOffsetY = 40f;

        private const float ShotLife = 1.6f;

        public static void Collect(CombatContext context, ColorType color, List<MethodRenderItem> output)
        {
            var ultimateConfigData = GameRoot.Instance.UltimateConfigDataContainer.Data;
            if (SkillEffects.Has(ultimateConfigData.GoldDragonVisualPath) == false)
            {
                return;
            }
            var dragons = context.Chart.BabyDragonList;
            for(int i = 0; i < dragons.Count; ++i)
            {
                var dragon = dragons[i];
                if (dragon.Gone)
                {
                    continue;
                }
                output.Add(new MethodRenderItem
                {
                    Owner = dragon,
                    X = dragon.X,
                    Y = dragon.Y,
                    Angle = SkillTargets.Forward,
                    Fade = 1f,
                    VisualPath = ultimateConfigData.GoldDragonVisualPath,
                    Color = color,
                });
            }
        }

        public static bool Cast(CombatContext context, float damageMultiplier)
        {
            if (context == null || context.Over)
            {
                return false;
            }

            var slots = GameRoot.Instance.UltimateBabyDragonSlotDataContainer.OrderedList;
            var dragons = context.Chart.BabyDragonList;

            dragons.Clear();
            for(int i = 0; i < slots.Count && i < ElpisUltimate.Value(ElpisUltimateType.BabyDragon, UltimateValueType.Count); ++i)
            {
                var slot = slots[i];
                dragons.Add(new BabyDragon
                {
                    OffsetY = slot.OffsetY,
                    X = FieldWorld.ViewX0(context) + CombatContext.ViewW * 0.5f + slot.OffsetX,
                    Y = CombatContext.ViewH * EnterStartYFraction + slot.OffsetY,
                    FireTimer = 0.35f + i * 0.11f,
                    Direction = slot.OffsetX == 0f ? 0 : (slot.OffsetX < 0f ? -1 : 1),
                });
            }

            context.Chart.BabyDragonPhase = BabyDragonPhase.Enter;
            context.Chart.BabyDragonElapsed = 0f;
            context.Chart.BabyDragonMultiplier = damageMultiplier <= 0f ? 1f : damageMultiplier;
            return dragons.Count > 0;
        }

        public static void Tick(CombatContext context, float dt)
        {
            var chart = context.Chart;
            var dragons = chart.BabyDragonList;
            if (dragons.Count == 0)
            {
                return;
            }

            var config = GameRoot.Instance.ElpisConfigDataContainer.Data;
            chart.BabyDragonElapsed += dt;

            var alive = 0;
            for(int i = 0; i < dragons.Count; ++i)
            {
                if (dragons[i].Gone == false)
                {
                    alive++;
                }
            }
            if (alive == 0)
            {
                dragons.Clear();
                return;
            }

            switch (chart.BabyDragonPhase)
            {
                case BabyDragonPhase.Enter:
                    TickEnter(chart, dragons, config);
                    break;
                case BabyDragonPhase.Fire:
                    TickFire(context, chart, dragons, config, dt);
                    break;
                default:
                    TickExit(context, dragons, config, dt);
                    break;
            }

        }

        private static void TickEnter(CombatChartState chart, List<BabyDragon> dragons, ElpisConfigData config)
        {
            var t = Utility.CurveTable.Progress(chart.BabyDragonElapsed, ElpisUltimate.Value(ElpisUltimateType.BabyDragon, UltimateValueType.EnterSeconds));
            var ease = Utility.CurveTable.EaseOutCubic(t);
            var hold = CombatContext.ViewH * ElpisUltimate.Value(ElpisUltimateType.BabyDragon, UltimateValueType.HoldFraction);

            for(int i = 0; i < dragons.Count; ++i)
            {
                var dragon = dragons[i];
                if (dragon.Gone)
                {
                    continue;
                }
                var from = CombatContext.ViewH * EnterStartYFraction + dragon.OffsetY;
                dragon.Y = from + (hold + dragon.OffsetY - from) * ease;
            }

            if (t >= 1f)
            {
                chart.BabyDragonPhase = BabyDragonPhase.Fire;
                chart.BabyDragonElapsed = 0f;
            }
        }

        private static void TickFire(CombatContext context, CombatChartState chart,
            List<BabyDragon> dragons, ElpisConfigData config, float dt)
        {
            var shotsPerSecond = ElpisUltimate.Value(ElpisUltimateType.BabyDragon, UltimateValueType.Burst) / ElpisUltimate.Value(ElpisUltimateType.BabyDragon, UltimateValueType.FireCooldown);
            var damage = ElpisUltimate.BabyShotDamage;

            for(int i = 0; i < dragons.Count; ++i)
            {
                var dragon = dragons[i];
                if (dragon.Gone)
                {
                    continue;
                }
                dragon.Y -= ElpisUltimate.Value(ElpisUltimateType.BabyDragon, UltimateValueType.RiseSpeed) * dt;

                dragon.FireTimer -= dt;
                if (dragon.FireTimer <= 0f && context.EnemyList.Count > 0 && context.Over == false)
                {
                    dragon.FireTimer = ElpisUltimate.Value(ElpisUltimateType.BabyDragon, UltimateValueType.FireCooldown);
                    dragon.Burst = (int)ElpisUltimate.Value(ElpisUltimateType.BabyDragon, UltimateValueType.Burst);
                    dragon.BurstTimer = 0f;
                }
                if (dragon.Burst <= 0)
                {
                    continue;
                }

                dragon.BurstTimer -= dt;
                if (dragon.BurstTimer > 0f)
                {
                    continue;
                }
                dragon.Burst--;
                dragon.BurstTimer = ElpisUltimate.Value(ElpisUltimateType.BabyDragon, UltimateValueType.BurstGap);
                Fire(context, dragon, config, damage, i);
            }

            if (chart.BabyDragonElapsed >= ElpisUltimate.Value(ElpisUltimateType.BabyDragon, UltimateValueType.DurationSeconds))
            {
                BeginExit(context);
            }
        }

        public static void BeginExit(CombatContext context)
        {
            var chart = context.Chart;
            var dragons = chart.BabyDragonList;
            if (dragons.Count == 0 || chart.BabyDragonPhase == BabyDragonPhase.Exit)
            {
                return;
            }
            chart.BabyDragonPhase = BabyDragonPhase.Exit;
            for(int i = 0; i < dragons.Count; ++i)
            {
                var dragon = dragons[i];
                if (dragon.Gone)
                {
                    continue;
                }
                dragon.ExitAngle = dragon.Direction == 0
                    ? -(float)Math.PI / 2f
                    : (dragon.Direction < 0 ? -(float)Math.PI * 0.78f : -(float)Math.PI * 0.22f);
                dragon.Speed = ExitStartSpeed;
            }
        }

        private static void TickExit(CombatContext context, List<BabyDragon> dragons, ElpisConfigData config, float dt)
        {
            for(int i = 0; i < dragons.Count; ++i)
            {
                var dragon = dragons[i];
                if (dragon.Gone)
                {
                    continue;
                }
                dragon.Speed = Math.Min(ElpisUltimate.Value(ElpisUltimateType.BabyDragon, UltimateValueType.ExitSpeed),
                    dragon.Speed + ElpisUltimate.Value(ElpisUltimateType.BabyDragon, UltimateValueType.ExitAcceleration) * dt);
                dragon.X += (float)Math.Cos(dragon.ExitAngle) * dragon.Speed * dt;
                dragon.Y += (float)Math.Sin(dragon.ExitAngle) * dragon.Speed * dt;
                var viewX0 = FieldWorld.ViewX0(context);
                if (dragon.Y < -ExitOffscreenMargin || dragon.X < viewX0 - ExitSideMargin
                    || dragon.X > viewX0 + CombatContext.ViewW + ExitSideMargin)
                {
                    dragon.Gone = true;
                }
            }
        }

        private static void Fire(CombatContext context, BabyDragon dragon, ElpisConfigData config, float damage, int rank)
        {
            if (damage <= 0f)
            {
                return;
            }
            var muzzleY = dragon.Y - MuzzleOffsetY;
            var target = ElpisUltimate.ToughestInView(context, rank) ?? CombatTargets.NearestInView(context, dragon.X, dragon.Y - AimOffsetY);
            var angle = target != null
                ? (float)Math.Atan2(target.Y - muzzleY, target.X - dragon.X)
                : -(float)Math.PI / 2f;

            DeployWeapons.AddAllyShot(context, dragon.X, muzzleY, angle, ElpisUltimate.Value(ElpisUltimateType.BabyDragon, UltimateValueType.BulletSpeed),
                damage, ShotLife, ElpisUltimate.Value(ElpisUltimateType.BabyDragon, UltimateValueType.BulletWidth) * 0.5f,
                GameRoot.Instance.UltimateDataContainer.Get(ElpisUltimateType.BabyDragon).SourceName, 0, false, false, false);
        }
    }

    public enum BabyDragonPhase
    {
        Enter,
        Fire,
        Exit,
    }

    public class BabyDragon
    {
        public float X;

        public float Y;

        public float OffsetY;

        public float FireTimer;

        public int Burst;

        public float BurstTimer;

        public float ExitAngle;

        public float Speed;

        public int Direction;

        public bool Gone;
    }
}
