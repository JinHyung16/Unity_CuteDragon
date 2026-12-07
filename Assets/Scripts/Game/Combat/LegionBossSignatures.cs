using System;
using Game.Core;
using Game.DataLoader;
using Game.Utility;

namespace Game.Combat
{
    public static class LegionBossSignatures
    {
        private static int _riverSerial;

        public static void Tick(LegionBossState state, float dt)
        {
            if (state.RiverGroup == 0)
            {
                return;
            }
            state.RiverAge += dt;
            if (state.RiverWarnT > 0f)
            {
                state.RiverWarnT -= dt;
            }
            if (state.RiverAge >= state.RiverRow.LifeSeconds)
            {
                state.RiverGroup = 0;
            }
        }

        public static float DoomSeed(CombatContext context, Enemy enemy, LegionBossPatternData row, bool enraged)
        {
            var count = BossShots.Count(row, enraged);
            var left = context.Field.CamX - CombatContext.ViewW * 0.5f;
            var y = enemy.Y + enemy.R + row.Radius;
            for(int i = 0; i < count; ++i)
            {
                var x = left + CombatContext.ViewW * (i + 0.5f) / count;
                var shot = BossShots.Shot(context, enemy, x, y, BossShots.Down, 0f, row.Radius, row.LifeSeconds,
                    row.SpriteType);
                if (shot == null)
                {
                    break;
                }
                shot.Big = row.IsBig;
                shot.Fuse = row.FuseSeconds;
                shot.FuseStart = row.FuseSeconds;
                shot.BurstCount = row.BurstCount;
                shot.BurstSpeed = row.BurstSpeed;
                shot.BurstRadius = row.SplitRadius;
                shot.BurstSprite = row.SecondSpriteType;
                shot.HitsLeft = row.HitsToBreak;
            }
            return row.FuseSeconds;
        }

        public static float DiscordApple(CombatContext context, Enemy enemy, LegionBossPatternData row,
            DivisionBossMuzzleType muzzle)
        {
            BossShots.Origin(enemy, muzzle, out var x, out var y);
            var player = context.PlayerState;
            var holdX = player.X;
            var holdY = player.Y - row.HoldDistance;
            var dx = holdX - x;
            var dy = holdY - y;
            var reach = (float)Math.Sqrt(dx * dx + dy * dy) / row.Speed + row.TelegraphSeconds;
            var shot = BossShots.Shot(context, enemy, x, y, (float)Math.Atan2(dy, dx), row.Speed, row);
            if (shot == null)
            {
                return 0f;
            }
            shot.Life += reach;
            shot.StopX = holdX;
            shot.StopY = holdY;
            shot.StopFuse = row.TelegraphSeconds;
            shot.BurstCount = row.BurstCount;
            shot.BurstSpeed = row.BurstSpeed;
            shot.BurstRadius = row.SplitRadius;
            shot.BurstSprite = row.SecondSpriteType;
            shot.BurstOrbitRate = row.CurveRate;
            return reach;
        }

        public static float FalseFlame(CombatContext context, Enemy enemy, BossSteps steps, LegionBossPatternData row,
            bool enraged, DivisionBossMuzzleType muzzle)
        {
            BossShots.Origin(enemy, muzzle, out var x, out var y);
            var player = context.PlayerState;
            var dx = player.X - x;
            var dy = player.Y - y;
            var distance = (float)Math.Sqrt(dx * dx + dy * dy);
            var aim = (float)Math.Atan2(dy, dx);
            DivisionBossTelegraphs.Ray(context, x, y, aim, distance, row.Radius * 2f, row.TelegraphSeconds);
            steps.Add(row.TelegraphSeconds, BossStepType.FlameVolley, row, muzzle, enraged, 0, aim, distance, x, y);
            var total = row.TelegraphSeconds + row.QueueGap * BossShots.Count(row, enraged);
            BossShots.Hold(enemy, total);
            return total;
        }

        public static void FlameVolley(BossSteps steps, ref BossStep step)
        {
            var count = BossShots.Count(step.Row, step.Enraged);
            for(int k = 0; k < count; ++k)
            {
                steps.Add(step.Row.QueueGap * k, BossStepType.FlameShot, step.Row, step.Muzzle, step.Enraged, k,
                    step.A, step.B, step.C, step.D);
            }
        }

        public static void FlameShot(CombatContext context, Enemy enemy, ref BossStep step)
        {
            var row = (LegionBossPatternData)step.Row;
            var shot = BossShots.Shot(context, enemy, step.C, step.D, step.A, row.Speed, row);
            if (shot == null)
            {
                return;
            }
            shot.BendT = Math.Max(0f, (step.B - row.BendDistance) / row.Speed);
            shot.BendTurn = step.Index % 2 == 0 ? row.BendAngle : -row.BendAngle;
        }

        public static float ClockHands(CombatContext context, Enemy enemy, LegionBossData boss, LegionBossBeamData row,
            bool enraged)
        {
            LegionBossMuzzles.Local(enemy.LegionBoss.Variant, LegionBossMuzzles.Group(row.MuzzleGroupType)[0],
                out var x, out var y);
            var total = 0f;
            for(int i = 0; i < row.BeamCount; ++i)
            {
                var beam = BossBeams.Cast(context, enemy, row, enraged, x, y, boss.PrimaryColor, boss.SecondColor);
                beam.AngleMode = DivisionBossBeamAngleType.Step;
                beam.Angle = BossShots.Down;
                beam.StepAngle = i % 2 == 0 ? row.StepAngle : -row.StepAngle;
                beam.StepSeconds = row.StepSeconds;
                beam.StepWarn = row.StepWarnSeconds;
                beam.StepLimit = row.StepLimitAngle;
                beam.ToBottom = true;
                beam.Mirrored = true;
                total = beam.Warn + beam.Duration;
            }
            BossShots.Hold(enemy, total);
            return total;
        }

        private static float BodyBottom(Enemy enemy, LegionBossPatternData row)
        {
            return enemy.Y + enemy.R * row.BodyBottomFraction + row.BodyClearance;
        }

        public static float LetheRiver(CombatContext context, Enemy enemy, LegionBossState state, LegionBossPatternData row,
            bool enraged, DivisionBossMuzzleType muzzle)
        {
            var field = context.Field;
            state.RiverRow = row;
            state.RiverGroup = ++_riverSerial;
            state.RiverAge = 0f;
            state.RiverLeft = field.CamX - CombatContext.ViewW * 0.5f - row.ZigZagAmplitude;
            state.RiverRight = field.CamX + CombatContext.ViewW * 0.5f + row.ZigZagAmplitude;
            state.RiverTop = BodyBottom(enemy, row);
            state.RiverRows = BossShots.Waves(row, enraged);
            state.RiverGapX = PickGap((state.RiverLeft + state.RiverRight) * 0.5f, row, float.NaN);
            state.RiverWarnT = 0f;

            var spacing = row.Radius * 2f;
            for(int r = 0; r < state.RiverRows; ++r)
            {
                for(float cx = state.RiverLeft + row.Radius; cx < state.RiverRight; cx += spacing)
                {
                    if (Math.Abs(cx - state.RiverGapX) < row.GapWidth * 0.5f)
                    {
                        continue;
                    }
                    if (RiverShot(context, enemy, state, cx, r) == null)
                    {
                        return 0f;
                    }
                }
            }

            var duration = BossShots.Duration(row, enraged);
            var steps = state.Steps;
            for(float move = row.GapMoveSeconds; move < duration; move += row.GapMoveSeconds)
            {
                steps.Add(move - row.TelegraphSeconds, BossStepType.RiverWarn, row, muzzle, enraged, 0,
                    0f, 0f, 0f, 0f);
                steps.Add(move, BossStepType.RiverMove, row, muzzle, enraged, 0, 0f, 0f, 0f, 0f);
            }
            return duration;
        }

        public static float HubrisStairs(CombatContext context, Enemy enemy, LegionBossState state, LegionBossPatternData row,
            bool enraged, DivisionBossMuzzleType muzzle)
        {
            var field = context.Field;
            state.RiverRow = row;
            state.RiverGroup = ++_riverSerial;
            state.RiverAge = 0f;
            state.RiverLeft = field.CamX - CombatContext.ViewW * 0.5f;
            state.RiverRight = field.CamX + CombatContext.ViewW * 0.5f;
            state.RiverTop = BodyBottom(enemy, row);
            state.RiverRows = 1;
            state.RiverWarnT = 0f;

            var rows = BossShots.Waves(row, enraged);
            var half = row.GapWidth * 0.5f;
            var gap = PickGap((state.RiverLeft + state.RiverRight) * 0.5f, row, float.NaN);
            var shift = RandomUtil.Value < 0.5d ? -row.GapWidth : row.GapWidth;
            var steps = state.Steps;
            for(int r = 0; r < rows; ++r)
            {
                var at = row.TelegraphSeconds + r * row.GapMoveSeconds;
                steps.Add(at - row.TelegraphSeconds, BossStepType.StairWarn, row, muzzle, enraged, 0, gap, state.RiverTop, 0f, 0f);
                steps.Add(at, BossStepType.StairRow, row, muzzle, enraged, 0, gap, state.RiverTop, 0f, 0f);
                if (gap + shift - half < state.RiverLeft || gap + shift + half > state.RiverRight)
                {
                    shift = -shift;
                }
                gap += shift;
            }
            return row.TelegraphSeconds + rows * row.GapMoveSeconds;
        }

        public static void StairWarn(LegionBossState state, ref BossStep step)
        {
            if (state.RiverGroup == 0)
            {
                return;
            }
            state.RiverNextGapX = step.A;
            state.RiverTop = step.B - state.RiverRow.Speed * state.RiverAge;
            state.RiverWarnT = state.RiverRow.TelegraphSeconds;
        }

        public static void StairRow(CombatContext context, Enemy enemy, LegionBossState state, ref BossStep step)
        {
            if (state.RiverGroup == 0)
            {
                return;
            }
            var row = state.RiverRow;
            var half = row.GapWidth * 0.5f;
            for(float cx = state.RiverLeft + row.Radius; cx < state.RiverRight; cx += row.Radius * 2f)
            {
                if (Math.Abs(cx - step.A) < half)
                {
                    continue;
                }
                var shot = BossShots.Shot(context, enemy, cx, step.B, BossShots.Down, row.Speed, row);
                if (shot == null)
                {
                    return;
                }
                shot.Group = state.RiverGroup;
            }
            state.RiverWarnT = 0f;
        }

        public static void RiverWarn(CombatContext context, LegionBossState state)
        {
            if (state.RiverGroup == 0)
            {
                return;
            }
            state.RiverNextGapX = PickGap((state.RiverLeft + state.RiverRight) * 0.5f, state.RiverRow, state.RiverGapX);
            state.RiverWarnT = state.RiverRow.TelegraphSeconds;
        }

        public static void RiverMove(CombatContext context, Enemy enemy, LegionBossState state)
        {
            if (state.RiverGroup == 0)
            {
                return;
            }
            var row = state.RiverRow;
            var half = row.GapWidth * 0.5f;
            var shift = Meander(row, state.RiverAge);
            var shots = context.EnemyShotList;
            for(int i = 0; i < shots.Count; ++i)
            {
                var fs = shots[i];
                if (fs.Removed || fs.Group != state.RiverGroup)
                {
                    continue;
                }
                if (Math.Abs(fs.X - shift - state.RiverNextGapX) < half)
                {
                    fs.Removed = true;
                }
            }

            var spacing = row.Radius * 2f;
            for(int r = 0; r < state.RiverRows; ++r)
            {
                for(float cx = state.RiverLeft + row.Radius; cx < state.RiverRight; cx += spacing)
                {
                    if (Math.Abs(cx - state.RiverGapX) >= half || Math.Abs(cx - state.RiverNextGapX) < half)
                    {
                        continue;
                    }
                    var shot = RiverShot(context, enemy, state, cx, r);
                    if (shot == null)
                    {
                        break;
                    }
                    shot.X += shift;
                    shot.Y += row.Speed * state.RiverAge;
                    shot.BehaviorAge = state.RiverAge;
                    shot.Life -= state.RiverAge;
                }
            }
            state.RiverGapX = state.RiverNextGapX;
            state.RiverWarnT = 0f;
        }

        public static bool RiverWarnLine(LegionBossState state, out float x0, out float x1, out float top,
            out float bottom)
        {
            x0 = x1 = top = bottom = 0f;
            if (state.RiverGroup == 0 || state.RiverWarnT <= 0f)
            {
                return false;
            }
            var row = state.RiverRow;
            var shift = Meander(row, state.RiverAge);
            var spacing = row.Radius * 2f;
            x0 = state.RiverNextGapX - row.GapWidth * 0.5f + shift;
            x1 = state.RiverNextGapX + row.GapWidth * 0.5f + shift;
            bottom = state.RiverTop + row.Speed * state.RiverAge + spacing;
            top = bottom - spacing * (state.RiverRows + 1);
            return true;
        }

        public static float Meander(LegionBossPatternData row, float age)
        {
            var u = age * row.ZigZagRate + 0.5f;
            var turn = (int)Math.Floor(u);
            var fraction = u - turn;
            return (turn % 2 == 0 ? 1f : -1f) * row.ZigZagAmplitude * (2f * fraction - 1f);
        }

        private static EnemyShot RiverShot(CombatContext context, Enemy enemy, LegionBossState state, float x, int rowIndex)
        {
            var row = state.RiverRow;
            var shot = BossShots.Shot(context, enemy, x, state.RiverTop - rowIndex * row.Radius * 2f, BossShots.Down,
                row.Speed, row);
            if (shot == null)
            {
                return null;
            }
            shot.Behavior = EnemyShotBehaviorType.ZigZag;
            shot.Group = state.RiverGroup;
            shot.Margin = row.ZigZagAmplitude + row.Radius * 2f;
            return shot;
        }

        private static float PickGap(float centerX, LegionBossPatternData row, float avoid)
        {
            var half = row.GapWidth * 0.5f;
            var left = centerX - CombatContext.ViewW * 0.5f + half;
            var right = centerX + CombatContext.ViewW * 0.5f - half;
            if (float.IsNaN(avoid))
            {
                return left + (float)RandomUtil.Value * (right - left);
            }
            var span = right - left - row.GapWidth * 2f;
            var x = left + (float)RandomUtil.Value * span;
            return x >= avoid - row.GapWidth ? x + row.GapWidth * 2f : x;
        }
    }
}
