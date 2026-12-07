using System;
using Game.Core;
using Game.DataLoader;
using Game.Utility;

namespace Game.Combat
{
    public static class BossMoves
    {
        public const float FreezeHeld = 99f;

        public static void Start(CombatContext context, Enemy enemy, BossMoveState move, BossMoveType type,
            bool enraged, string primary, string second)
        {
            var row = GameRoot.Instance.BossMoveDataContainer.Get(type);
            var player = context.PlayerState;
            move.Type = type;
            move.T = 0f;
            move.PathHit = false;
            move.HomeX = enemy.X;
            move.HomeY = enemy.Y;
            move.FromX = enemy.X;
            move.FromY = enemy.Y;
            move.WarnSeconds = enraged ? row.EnrageWarnSeconds : row.WarnSeconds;
            move.ChainLeft = Math.Max(0, (enraged ? row.EnrageChainCount : row.ChainCount) - 1);
            enemy.LaserFreezeT = FreezeHeld;

            switch (type)
            {
                case BossMoveType.Breath:
                {
                    var beam = DivisionBossBeams.Cast(context, enemy);
                    if (enemy.LegionBoss != null)
                    {
                        LegionBossMuzzles.Local(enemy.LegionBoss.Variant, DivisionBossMuzzleType.Nose, out beam.LocalX, out beam.LocalY);
                    }
                    beam.AngleMode = DivisionBossBeamAngleType.Fixed;
                    beam.Angle = BossShots.Down;
                    beam.Warn = move.WarnSeconds;
                    beam.Duration = row.ActSeconds;
                    beam.Width = row.Size;
                    beam.HitMultiplier = row.DamageMultiplier;
                    BossBeams.Tint(beam, primary, second);
                    move.Phase = BossMovePhaseType.Warn;
                    return;
                }
                default:
                    Aim(context, enemy, move, row);
                    move.Phase = BossMovePhaseType.Warn;
                    return;
            }
        }

        private static void Aim(CombatContext context, Enemy enemy, BossMoveState move, BossMoveData row)
        {
            var player = context.PlayerState;
            if (move.Type == BossMoveType.Claw)
            {
                move.TargetX = player.X;
                move.TargetY = player.Y - row.Size - enemy.R;
                move.Facing = BossShots.Down;
                ClawSpot(enemy, move, row, out var spotX, out var spotY);
                DivisionBossTelegraphs.Zone(context, spotX, spotY, row.Size, move.WarnSeconds + row.MoveSeconds);
                return;
            }
            move.TargetX = player.X;
            move.TargetY = player.Y;
            enemy.Angle = (float)Math.Atan2(move.TargetY - enemy.Y, move.TargetX - enemy.X);
            if (move.Path)
            {
                var reachX = move.TargetX + (float)Math.Cos(enemy.Angle) * enemy.R;
                var reachY = move.TargetY + (float)Math.Sin(enemy.Angle) * enemy.R;
                DivisionBossTelegraphs.Add(context, enemy.X, enemy.Y, reachX, reachY, enemy.R * 2f, move.WarnSeconds);
                return;
            }
            DivisionBossTelegraphs.Zone(context, move.TargetX, move.TargetY, enemy.R, move.WarnSeconds);
        }

        private static bool Chain(CombatContext context, Enemy enemy, BossMoveState move, BossMoveData row)
        {
            if (move.ChainLeft <= 0 || context.Over)
            {
                return false;
            }
            move.ChainLeft--;
            move.FromX = enemy.X;
            move.FromY = enemy.Y;
            move.PathHit = false;
            move.WarnSeconds = row.ChainWarnSeconds;
            Aim(context, enemy, move, row);
            Next(move, BossMovePhaseType.Warn);
            return true;
        }

        public static void StartDash(CombatContext context, Enemy enemy, BossMoveState move, string primary, int chainCount)
        {
            move.Path = true;
            Start(context, enemy, move, BossMoveType.Ram, false, primary, primary);
            move.ChainLeft = Math.Max(0, chainCount - 1);
        }

        public static bool Tick(CombatContext context, Enemy enemy, DamageSystem damage, BossMoveState move, float dt)
        {
            var row = GameRoot.Instance.BossMoveDataContainer.Get(move.Type);
            move.T += dt;
            enemy.LaserFreezeT = FreezeHeld;
            switch (move.Type)
            {
                case BossMoveType.Claw:
                    TickClaw(context, enemy, damage, move, row);
                    break;
                case BossMoveType.Breath:
                    TickBreath(context, enemy, move, row, dt);
                    break;
                default:
                    TickRam(context, enemy, damage, move, row);
                    break;
            }
            if (move.Active)
            {
                return true;
            }
            enemy.LaserFreezeT = 0f;
            return false;
        }

        private static void TickClaw(CombatContext context, Enemy enemy, DamageSystem damage, BossMoveState move,
            BossMoveData row)
        {
            switch (move.Phase)
            {
                case BossMovePhaseType.Warn:
                {
                    Gather(context, enemy, move, row);
                    if (move.T < move.WarnSeconds)
                    {
                        return;
                    }
                    Next(move, BossMovePhaseType.Approach);
                    return;
                }
                
                case BossMovePhaseType.Approach:
                {
                    var k = Progress(move.T, row.MoveSeconds);
                    enemy.X = move.FromX + (move.TargetX - move.FromX) * k * k;
                    enemy.Y = move.FromY + (move.TargetY - move.FromY) * k * k;
                    if (k < 1f)
                    {
                        return;
                    }
                    ClawSpot(enemy, move, row, out var strikeX, out var strikeY);
                    SkillEffects.FoeStrike(context, row.StrikeVisualPath, row.StrikeColorType, strikeX, strikeY,
                        move.Facing, row.Size);
                    SkillEffects.FoeStrike(context, row.ImpactVisualPath, row.StrikeColorType, strikeX, strikeY, 0f, row.Size * 1.5f);
                    enemy.StrikeCount++;
                    CombatFx.Shake(context, row.ImpactShake);
                    if (CombatCollision.TouchesElpis(context, strikeX, strikeY, row.Size) && damage.ElpisHittable())
                    {
                        damage.HitPlayerScaled(row.DamageMultiplier * SkillStatus.AttackScale(enemy) * LegionBossCombat.BodyScale(enemy), false);
                    }
                    Next(move, BossMovePhaseType.Act);
                    return;
                }
                
                case BossMovePhaseType.Act:
                {
                    if (move.T < row.ActSeconds || Chain(context, enemy, move, row))
                    {
                        return;
                    }
                    move.FromX = enemy.X;
                    move.FromY = enemy.Y;
                    Next(move, BossMovePhaseType.Return);
                    return;
                }
                default:
                    Return(enemy, move, row);
                    return;
            }
        }

        private static void ClawSpot(Enemy enemy, BossMoveState move, BossMoveData row, out float x, out float y)
        {
            x = move.TargetX;
            y = move.TargetY + enemy.R + row.Size;
        }

        private static void TickBreath(CombatContext context, Enemy enemy, BossMoveState move, BossMoveData row,
            float dt)
        {
            switch (move.Phase)
            {
                case BossMovePhaseType.Warn:
                    if (move.T >= move.WarnSeconds)
                    {
                        Next(move, BossMovePhaseType.Act);
                    }
                    return;
                case BossMovePhaseType.Act:
                {
                    var dx = context.PlayerState.X - enemy.X;
                    var step = row.FollowSpeed * dt;
                    enemy.X += Math.Abs(dx) < step ? dx : Math.Sign(dx) * step;
                    if (move.T < row.ActSeconds)
                    {
                        return;
                    }
                    move.FromX = enemy.X;
                    move.FromY = enemy.Y;
                    Next(move, BossMovePhaseType.Return);
                    return;
                }
                default:
                    Return(enemy, move, row);
                    return;
            }
        }

        private static void TickRam(CombatContext context, Enemy enemy, DamageSystem damage, BossMoveState move,
            BossMoveData row)
        {
            switch (move.Phase)
            {
                case BossMovePhaseType.Warn:
                {
                    Gather(context, enemy, move, row);
                    if (move.T < move.WarnSeconds)
                    {
                        return;
                    }
                    move.FromX = enemy.X;
                    move.FromY = enemy.Y;
                    CombatFx.Shake(context, row.DashShake);
                    Next(move, BossMovePhaseType.Approach);
                    return;
                }
                case BossMovePhaseType.Approach:
                {
                    var k = Progress(move.T, row.MoveSeconds);
                    var lastX = enemy.X;
                    var lastY = enemy.Y;
                    enemy.X = move.FromX + (move.TargetX - move.FromX) * k * k;
                    enemy.Y = move.FromY + (move.TargetY - move.FromY) * k * k;
                    if (move.Path && enemy.Elite != null)
                    {
                        SkillEffects.HoldFoe(context, enemy, enemy.Elite.Row.DashTrailVisualPath, enemy.Elite.Row.DashTrailColorType,
                            enemy.X, enemy.Y, (float)Math.Atan2(enemy.Y - lastY, enemy.X - lastX), enemy.R);
                    }
                    SkillEffects.HoldFoe(context, move, row.TrailVisualPath, row.StrikeColorType, enemy.X, enemy.Y,
                        (float)Math.Atan2(enemy.Y - lastY, enemy.X - lastX), enemy.R);
                    if (move.PathHit == false
                        && CombatCollision.ElpisInSegment(context, lastX, lastY, enemy.X, enemy.Y, enemy.R * 2f)
                        && damage.ElpisHittable())
                    {
                        move.PathHit = true;
                        damage.HitPlayer(PlayerHitType.Body, false, SkillStatus.AttackScale(enemy), LegionBossCombat.BodyScale(enemy));
                    }
                    if (k < 1f)
                    {
                        return;
                    }
                    CombatFx.Shake(context, row.ImpactShake);
                    SkillEffects.FoeStrike(context, row.ImpactVisualPath, row.StrikeColorType, enemy.X, enemy.Y, 0f, enemy.R * 2.4f);
                    Burst(context, enemy, row);
                    Next(move, BossMovePhaseType.Act);
                    return;
                }
                case BossMovePhaseType.Act:
                {
                    enemy.Angle = BossShots.Down;
                    if (move.T < row.ActSeconds || Chain(context, enemy, move, row))
                    {
                        return;
                    }
                    move.FromX = enemy.X;
                    move.FromY = enemy.Y;
                    Next(move, BossMovePhaseType.Return);
                    return;
                }
                default:
                    Return(enemy, move, row);
                    return;
            }
        }

        private static void Gather(CombatContext context, Enemy enemy, BossMoveState move, BossMoveData row)
        {
            if (enemy.Type == EnemyType.StoneSentinel)
            {
                return;
            }
            SkillEffects.HoldFoe(context, move, row.GatherVisualPath, row.StrikeColorType, enemy.X, enemy.Y, enemy.Angle, enemy.R * 1.6f);
        }

        private static void Burst(CombatContext context, Enemy enemy, BossMoveData row)
        {
            if (row.BossMoveType != BossMoveType.DiveChain)
            {
                return;
            }
            var shard = GameRoot.Instance.LegionBossPatternDataContainer.Of(LegionBossPatternType.DiveChain);
            BossShots.Ring(context, enemy, enemy.X, enemy.Y, shard.BurstCount, (float)(RandomUtil.Value * Math.PI * 2d),
                shard.BurstSpeed, shard.Radius, shard.LifeSeconds, shard.SpriteType);
        }

        private static void Return(Enemy enemy, BossMoveState move, BossMoveData row)
        {
            var k = Ease(Progress(move.T, row.ReturnSeconds));
            enemy.X = move.FromX + (move.HomeX - move.FromX) * k;
            enemy.Y = move.FromY + (move.HomeY - move.FromY) * k;
            if (move.T >= row.ReturnSeconds)
            {
                move.Clear();
            }
        }

        private static void Next(BossMoveState move, BossMovePhaseType phase)
        {
            move.Phase = phase;
            move.T = 0f;
        }

        private static float Progress(float t, float seconds)
        {
            return seconds <= 0f ? 1f : Math.Min(1f, t / seconds);
        }

        private static float Ease(float k)
        {
            return k * k * (3f - 2f * k);
        }
    }
}
