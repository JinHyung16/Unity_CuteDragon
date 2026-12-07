using System;
using Game.DataLoader;
using Game.Utility;

namespace Game.Combat
{
    public static class EliteShots
    {
        public static void Waves(BossSteps steps, BossStepType type, IBossShotRow row, float a, float b)
        {
            var waves = BossShots.Waves(row, false);
            for(int w = 0; w < waves; ++w)
            {
                steps.Add(row.WaveGap * w, type, row, DivisionBossMuzzleType.Core, false, w, a, b, 0f, 0f);
            }
        }

        public static void Spiral(CombatContext context, Enemy enemy, BossSteps steps, IBossShotRow row)
        {
            var start = BossShots.Aim(context, enemy.X, enemy.Y);
            var turn = RandomUtil.Value < 0.5d ? -row.AngleStep : row.AngleStep;
            var waves = BossShots.Waves(row, false);
            for(int w = 0; w < waves; ++w)
            {
                steps.Add(row.WaveGap * w, BossStepType.SpiralTick, row, DivisionBossMuzzleType.Core, false, w,
                    start + turn * w, 0f, 0f, 0f);
            }
        }

        public static void WhipArc(BossSteps steps, IBossShotRow row)
        {
            var waves = BossShots.Waves(row, false);
            var count = BossShots.Count(row, false);
            var side = RandomUtil.Value < 0.5d ? -1f : 1f;
            for(int w = 0; w < waves; ++w)
            {
                var start = BossShots.Down - side * row.AngleStep * (count - 1) * 0.5f;
                for(int k = 0; k < count; ++k)
                {
                    steps.Add(row.WaveGap * w + row.QueueGap * k, BossStepType.ChainTick, row,
                        DivisionBossMuzzleType.Core, false, k, start + side * row.AngleStep * k, 0f, 0f, 0f);
                }
                side = -side;
            }
        }

        public static void HoleRing(CombatContext context, Enemy enemy, BossSteps steps, IBossShotRow row)
        {
            var side = RandomUtil.Value < 0.5d ? -1f : 1f;
            Waves(steps, BossStepType.HoleRingWave, row, BossShots.Aim(context, enemy.X, enemy.Y), side);
        }

        public static void ScatterWave(CombatContext context, Enemy enemy, ref BossStep step)
        {
            var row = step.Row;
            var count = BossShots.Count(row, step.Enraged);
            for(int k = 0; k < count; ++k)
            {
                var jitter = (float)((RandomUtil.Value - 0.5d) * row.AimJitter);
                BossShots.Shot(context, enemy, enemy.X, enemy.Y,
                    BossShots.Down + BossShots.Spread(k, count, row.Spread) + jitter, row.Speed, row);
            }
        }

        public static void FlowerWave(CombatContext context, Enemy enemy, ref BossStep step)
        {
            var row = step.Row;
            var aim = BossShots.Aim(context, enemy.X, enemy.Y);
            var count = BossShots.Count(row, step.Enraged);
            var petal = enemy.R * ((EliteDivisionBossPatternData)row).ArmRadiusMultiplier;
            for(int k = 0; k < count; ++k)
            {
                var around = BossShots.Tau * k / count;
                BossShots.Shot(context, enemy, enemy.X + (float)Math.Cos(around) * petal,
                    enemy.Y + (float)Math.Sin(around) * petal, aim, row.Speed, row);
            }
        }

        public static void HoleRingWave(CombatContext context, Enemy enemy, ref BossStep step)
        {
            var row = step.Row;
            var count = BossShots.Count(row, step.Enraged);
            var center = step.A + step.B * row.AngleStep * step.Index;
            var slot = BossShots.Tau / count;
            for(int i = row.GapCount; i < count; ++i)
            {
                BossShots.Shot(context, enemy, enemy.X, enemy.Y, center + slot * (i - (row.GapCount - 1) * 0.5f),
                    row.Speed, row);
            }
        }

        public static void TimeBombWave(CombatContext context, Enemy enemy, ref BossStep step)
        {
            var row = step.Row;
            var player = context.PlayerState;
            var count = BossShots.Count(row, step.Enraged);
            for(int k = 0; k < count; ++k)
            {
                var stopX = player.X + BossShots.Spread(k, count, row.Spread) * row.BlastRadius;
                var stopY = player.Y - row.BlastRadius;
                var angle = (float)Math.Atan2(stopY - enemy.Y, stopX - enemy.X);
                var shot = BossShots.Shot(context, enemy, enemy.X, enemy.Y, angle, row.Speed, row);
                if (shot == null)
                {
                    return;
                }
                shot.StopX = stopX;
                shot.StopY = stopY;
                shot.StopFuse = row.TelegraphSeconds;
                shot.BurstCount = row.BurstCount;
                shot.BurstSpeed = row.BurstSpeed;
                shot.BurstRadius = row.SplitRadius;
                shot.BurstSprite = row.SecondSpriteType;
                shot.HitsLeft = 1;
            }
        }

        public static void StallWave(CombatContext context, Enemy enemy, ref BossStep step)
        {
            var row = step.Row;
            var aim = BossShots.Aim(context, enemy.X, enemy.Y);
            var count = BossShots.Count(row, step.Enraged);
            var stopY = context.Field.CamY;
            var wait = 0f;
            for(int k = 0; k < count; ++k)
            {
                var vy = (float)Math.Sin(aim + BossShots.Spread(k, count, row.Spread)) * row.Speed;
                if (vy > 0f)
                {
                    wait = Math.Max(wait, (stopY - enemy.Y) / vy);
                }
            }
            for(int k = 0; k < count; ++k)
            {
                var angle = aim + BossShots.Spread(k, count, row.Spread);
                var shot = BossShots.Shot(context, enemy, enemy.X, enemy.Y, angle, row.Speed, row);
                if (shot == null)
                {
                    return;
                }
                if (shot.Vy <= 0f || stopY <= enemy.Y)
                {
                    continue;
                }
                var t = (stopY - enemy.Y) / shot.Vy;
                shot.StopX = enemy.X + shot.Vx * t;
                shot.StopY = stopY;
                shot.LaunchT = wait + row.TelegraphSeconds;
                shot.LaunchVx = (float)Math.Cos(angle) * row.BurstSpeed;
                shot.LaunchVy = (float)Math.Sin(angle) * row.BurstSpeed;
            }
        }

        public static void TwinScatterWave(CombatContext context, Enemy enemy, ref BossStep step)
        {
            var row = step.Row;
            var offset = enemy.R * ((EliteDivisionBossPatternData)row).ArmRadiusMultiplier;
            var count = BossShots.Count(row, step.Enraged);
            for(int side = -1; side <= 1; side += 2)
            {
                for(int k = 0; k < count; ++k)
                {
                    var angle = BossShots.Down + (float)((RandomUtil.Value - 0.5d) * row.Spread);
                    var speed = row.Speed * (1f + (float)((RandomUtil.Value - 0.5d) * row.AimJitter));
                    BossShots.Shot(context, enemy, enemy.X + offset * side, enemy.Y, angle, speed, row);
                }
            }
        }
    }
}
