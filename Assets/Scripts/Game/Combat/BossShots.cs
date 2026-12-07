using System;
using Game.Core;
using Game.DataLoader;
using Game.Utility;

namespace Game.Combat
{
    public static class BossShots
    {
        public const float Down = (float)(Math.PI * 0.5d);

        public const float Tau = (float)(Math.PI * 2d);

        public static void Origin(Enemy enemy, DivisionBossMuzzleType muzzle, out float x, out float y)
        {
            if (enemy.LegionBoss != null)
            {
                LegionBossMuzzles.World(enemy, muzzle, out x, out y);
                return;
            }
            x = enemy.X;
            y = enemy.Y;
        }

        public static float Aim(CombatContext context, float x, float y)
        {
            var player = context.PlayerState;
            return (float)Math.Atan2(player.Y - y, player.X - x);
        }

        public static int Count(IBossShotRow row, bool enraged)
        {
            return enraged && row.EnrageCount > 0 ? row.EnrageCount : row.Count;
        }

        public static int Waves(IBossShotRow row, bool enraged)
        {
            return enraged && row.EnrageWaveCount > 0 ? row.EnrageWaveCount : row.WaveCount;
        }

        public static float Duration(IBossShotRow row, bool enraged)
        {
            return enraged && row.EnrageDurationSeconds > 0f ? row.EnrageDurationSeconds : row.DurationSeconds;
        }

        public static float Spread(int index, int count, float total)
        {
            if (count <= 1)
            {
                return 0f;
            }
            return (index - (count - 1) * 0.5f) / (count - 1) * total;
        }

        public static void Hold(Enemy enemy, float seconds)
        {
            if (enemy.LaserFreezeT < seconds)
            {
                enemy.LaserFreezeT = seconds;
            }
        }

        public static EnemyShot Shot(CombatContext context, Enemy enemy, float x, float y, float angle,
            float speed, float radius, float life, EnemyShotSpriteType sprite)
        {
            if (context.EnemyShotList.Count > CombatContext.EnemyShotCap)
            {
                return null;
            }
            var shot = context.Pools.EnemyShots.Get();
            shot.DamageScale = SkillStatus.AttackScale(enemy);
            shot.X = x;
            shot.Y = y;
            shot.Vx = (float)Math.Cos(angle) * speed;
            shot.Vy = (float)Math.Sin(angle) * speed;
            shot.R = radius;
            shot.Life = life;
            shot.FromBoss = true;
            EnemyShotSprites.Apply(shot, sprite);
            context.AddEnemyShot(shot);
            return shot;
        }

        public static EnemyShot Shot(CombatContext context, Enemy enemy, float x, float y, float angle,
            float speed, IBossShotRow row)
        {
            var sprite = row.SpriteType;
            if (sprite == EnemyShotSpriteType.CommonSphere && enemy.Elite != null
                && enemy.Elite.Row.ShotSpriteType != EnemyShotSpriteType.None)
            {
                sprite = enemy.Elite.Row.ShotSpriteType;
            }
            var shot = Shot(context, enemy, x, y, angle, speed, row.Radius, row.LifeSeconds, sprite);
            if (shot == null)
            {
                return null;
            }
            shot.Big = row.IsBig;
            shot.Behavior = row.BehaviorType;
            shot.BaseVx = shot.Vx;
            shot.BaseVy = shot.Vy;
            shot.ZigZagRate = row.ZigZagRate;
            shot.ZigZagAmplitude = row.ZigZagAmplitude;
            shot.Smooth = row.Smooth;
            shot.SplitCount = row.SplitCount;
            shot.SplitSpread = row.SplitSpread;
            shot.SplitSpeed = row.SplitSpeed;
            shot.SplitRadius = row.SplitRadius;
            shot.SplitSprite = row.SecondSpriteType;
            if (row.HomingSeconds > 0f)
            {
                shot.Homing = true;
                shot.HomeT = row.HomingSeconds;
                shot.HomeTurnRate = row.TurnRate;
            }
            return shot;
        }

        public static void Fan(CombatContext context, Enemy enemy, BossSteps steps, IBossShotRow row,
            bool enraged, DivisionBossMuzzleType muzzle)
        {
            Origin(enemy, muzzle, out var x, out var y);
            var aim = Aim(context, x, y);
            var waves = Waves(row, enraged);
            for(int w = 0; w < waves; ++w)
            {
                steps.Add(row.WaveGap * w, BossStepType.FanWave, row, muzzle, enraged, w, aim, 0f, 0f, 0f);
            }
        }

        public static void Ring(BossSteps steps, IBossShotRow row, bool enraged, DivisionBossMuzzleType muzzle)
        {
            var waves = Waves(row, enraged);
            for(int w = 0; w < waves; ++w)
            {
                steps.Add(row.WaveGap * w, BossStepType.RingWave, row, muzzle, enraged, w, 0f, 0f, 0f, 0f);
            }
        }

        public static void Spiral(CombatContext context, Enemy enemy, BossSteps steps, IBossShotRow row,
            bool enraged, DivisionBossMuzzleType muzzle)
        {
            Origin(enemy, muzzle, out var x, out var y);
            var start = Aim(context, x, y);
            var turn = RandomUtil.Value < 0.5d ? -row.AngleStep : row.AngleStep;
            var duration = Duration(row, enraged);
            var ticks = (int)Math.Round(duration / row.QueueGap);
            for(int i = 0; i < ticks; ++i)
            {
                steps.Add(row.QueueGap * i, BossStepType.SpiralTick, row, muzzle, enraged, i,
                    start + turn * i, 0f, 0f, 0f);
            }
        }

        public static void Chain(CombatContext context, Enemy enemy, BossSteps steps, IBossShotRow row,
            bool enraged, DivisionBossMuzzleType muzzle)
        {
            Origin(enemy, muzzle, out var x, out var y);
            var start = Aim(context, x, y);
            var turn = RandomUtil.Value < 0.5d ? -1f : 1f;
            var ticks = (int)Math.Round(Duration(row, enraged) / row.QueueGap);
            for(int i = 0; i < ticks; ++i)
            {
                var t = row.QueueGap * i;
                steps.Add(t, BossStepType.ChainTick, row, muzzle, enraged, i,
                    start + turn * row.Spread * (float)Math.Sin(row.AngleStep * t), 0f, 0f, 0f);
            }
        }

        public static void TwinStream(BossSteps steps, IBossShotRow row, bool enraged, DivisionBossMuzzleType muzzle)
        {
            var ticks = (int)Math.Round(Duration(row, enraged) / row.QueueGap);
            for(int i = 0; i < ticks; ++i)
            {
                steps.Add(row.QueueGap * i, BossStepType.TwinStreamTick, row, muzzle, enraged, i, 0f, 0f, 0f, 0f);
            }
        }

        public static void ZigZag(BossSteps steps, IBossShotRow row, bool enraged, DivisionBossMuzzleType muzzle)
        {
            var waves = Waves(row, enraged);
            for(int w = 0; w < waves; ++w)
            {
                steps.Add(row.WaveGap * w, BossStepType.ZigZagWave, row, muzzle, enraged, w, 0f, 0f, 0f, 0f);
            }
        }

        public static void AimedBurst(BossSteps steps, IBossShotRow row, bool enraged, DivisionBossMuzzleType muzzle)
        {
            var waves = Waves(row, enraged);
            var count = Count(row, enraged);
            for(int w = 0; w < waves; ++w)
            {
                for(int k = 0; k < count; ++k)
                {
                    steps.Add(row.WaveGap * w + row.QueueGap * k, BossStepType.AimedShot, row, muzzle,
                        enraged, k, 0f, 0f, 0f, 0f);
                }
            }
        }

        public static void Volley(BossSteps steps, BossStepType type, IBossShotRow row, bool enraged,
            DivisionBossMuzzleType muzzle)
        {
            var count = Count(row, enraged);
            for(int i = 0; i < count; ++i)
            {
                steps.Add(row.QueueGap * i, type, row, muzzle, enraged, i, 0f, 0f, 0f, 0f);
            }
        }

        public static void WhipArc(BossSteps steps, IBossShotRow row, bool enraged, DivisionBossMuzzleType muzzle)
        {
            var waves = Waves(row, enraged);
            var count = Count(row, enraged);
            var side = RandomUtil.Value < 0.5d ? -1f : 1f;
            for(int w = 0; w < waves; ++w)
            {
                for(int k = 0; k < count; ++k)
                {
                    steps.Add(row.WaveGap * w + row.QueueGap * k, BossStepType.ChainTick, row, muzzle, enraged, k,
                        Down + side * Spread(k, count, row.Spread), 0f, 0f, 0f);
                }
                side = -side;
            }
        }

        public static void Scatter(BossSteps steps, IBossShotRow row, bool enraged, DivisionBossMuzzleType muzzle)
        {
            var waves = Waves(row, enraged);
            for(int w = 0; w < waves; ++w)
            {
                steps.Add(row.WaveGap * w, BossStepType.ScatterWave, row, muzzle, enraged, w, 0f, 0f, 0f, 0f);
            }
        }

        public static void GapRing(CombatContext context, Enemy enemy, BossSteps steps, IBossShotRow row, bool enraged,
            DivisionBossMuzzleType muzzle)
        {
            Origin(enemy, muzzle, out var x, out var y);
            var aim = Aim(context, x, y);
            var side = RandomUtil.Value < 0.5d ? -1f : 1f;
            var waves = Waves(row, enraged);
            for(int w = 0; w < waves; ++w)
            {
                steps.Add(row.WaveGap * w, BossStepType.GapRingWave, row, muzzle, enraged, w, aim, side, 0f, 0f);
            }
        }

        public static void GapRingWave(CombatContext context, Enemy enemy, ref BossStep step)
        {
            var row = step.Row;
            Origin(enemy, step.Muzzle, out var x, out var y);
            var count = Count(row, step.Enraged);
            var center = step.A + step.B * row.AngleStep * step.Index;
            for(int i = 0; i < count; ++i)
            {
                var angle = center + Tau * i / count;
                var offset = (float)Math.Atan2(Math.Sin(angle - center), Math.Cos(angle - center));
                if (Math.Abs(offset) < ((LegionBossPatternData)row).GapWidth * 0.5f)
                {
                    continue;
                }
                Shot(context, enemy, x, y, angle, row.Speed, row);
            }
        }

        public static void GoldRain(BossSteps steps, LegionBossPatternData row, bool enraged, DivisionBossMuzzleType muzzle)
        {
            var waves = Waves(row, enraged);
            for(int w = 0; w < waves; ++w)
            {
                steps.Add(row.WaveGap * w, BossStepType.GoldRainWave, row, muzzle, enraged, w, -Down, row.Gravity, 0f, 0f);
            }
        }

        public static void GoldRainWave(CombatContext context, Enemy enemy, ref BossStep step)
        {
            var row = step.Row;
            Origin(enemy, step.Muzzle, out var x, out var y);
            var count = Count(row, step.Enraged);
            var rise = row.Speed * row.Speed / (2f * step.B) + row.Radius;
            for(int k = 0; k < count; ++k)
            {
                var shot = Shot(context, enemy, x, y, step.A + Spread(k, count, row.Spread), row.Speed, row);
                if (shot == null)
                {
                    return;
                }
                shot.Gravity = step.B;
                shot.Margin = Math.Max(shot.Margin, rise);
            }
        }

        public static void FanWave(CombatContext context, Enemy enemy, ref BossStep step)
        {
            var row = step.Row;
            Origin(enemy, step.Muzzle, out var x, out var y);
            var count = Count(row, step.Enraged);
            for(int k = 0; k < count; ++k)
            {
                Shot(context, enemy, x, y, step.A + Spread(k, count, row.Spread), row.Speed, row);
            }
        }

        public static void RingWave(CombatContext context, Enemy enemy, ref BossStep step)
        {
            var row = step.Row;
            Origin(enemy, step.Muzzle, out var x, out var y);
            var count = Count(row, step.Enraged);
            var center = Aim(context, x, y) + (float)((RandomUtil.Value - 0.5d) * row.AimJitter);
            var slot = Tau / count;
            for(int i = row.GapCount; i < count; ++i)
            {
                Shot(context, enemy, x, y, center + slot * (i - (row.GapCount - 1) * 0.5f), row.Speed, row);
            }
        }

        public static void SpiralTick(CombatContext context, Enemy enemy, ref BossStep step)
        {
            var row = step.Row;
            Origin(enemy, step.Muzzle, out var x, out var y);
            var arms = Count(row, step.Enraged);
            for(int a = 0; a < arms; ++a)
            {
                Shot(context, enemy, x, y, step.A + Tau * a / arms, row.Speed, row);
            }
        }

        public static void ChainTick(CombatContext context, Enemy enemy, ref BossStep step)
        {
            Origin(enemy, step.Muzzle, out var x, out var y);
            Shot(context, enemy, x, y, step.A, step.Row.Speed, step.Row);
        }

        public static void TwinStreamTick(CombatContext context, Enemy enemy, ref BossStep step)
        {
            Origin(enemy, step.Muzzle, out var x, out var y);
            var offset = enemy.R * step.Row.Spread;
            Shot(context, enemy, x - offset, y, Down, step.Row.Speed, step.Row);
            Shot(context, enemy, x + offset, y, Down, step.Row.Speed, step.Row);
        }

        public static void ZigZagWave(CombatContext context, Enemy enemy, BossSteps steps, ref BossStep step)
        {
            var row = step.Row;
            Origin(enemy, step.Muzzle, out var x, out var y);
            var aim = Aim(context, x, y);
            var count = Count(row, step.Enraged);
            for(int k = 0; k < count; ++k)
            {
                steps.Add(row.QueueGap * k, BossStepType.ZigZagShot, row, step.Muzzle, step.Enraged, k,
                    aim, 0f, 0f, 0f);
            }
        }

        public static void ZigZagShot(CombatContext context, Enemy enemy, ref BossStep step)
        {
            Origin(enemy, step.Muzzle, out var x, out var y);
            Shot(context, enemy, x, y, step.A, step.Row.Speed, step.Row);
        }

        public static void AimedShot(CombatContext context, Enemy enemy, ref BossStep step)
        {
            Origin(enemy, step.Muzzle, out var x, out var y);
            Shot(context, enemy, x, y, Aim(context, x, y), step.Row.Speed, step.Row);
        }

        public static void EyeShot(CombatContext context, Enemy enemy, ref BossStep step)
        {
            var x = enemy.X + step.A;
            Shot(context, enemy, x, enemy.Y, Aim(context, x, enemy.Y), step.Row.Speed, step.Row);
        }

        public static void EmberWave(CombatContext context, Enemy enemy, ref BossStep step)
        {
            var row = step.Row;
            var x = enemy.X + step.A;
            var side = step.A < 0f ? 1f : -1f;
            var center = (float)(Math.PI * 0.5d) + side * row.Spread * 0.75f;
            var count = Count(row, step.Enraged);
            for(int k = 0; k < count; ++k)
            {
                Shot(context, enemy, x, enemy.Y, center + Spread(k, count, row.Spread), row.Speed, row);
            }
            if (step.Row is EliteDivisionBossPatternData elite)
            {
                SkillEffects.FoeStrike(context, elite.VisualPath, ColorType.PublicElementFire, x, enemy.Y, center, enemy.R);
            }
        }

        public static void SplitBall(CombatContext context, Enemy enemy, ref BossStep step)
        {
            Origin(enemy, step.Muzzle, out var x, out var y);
            var shot = Shot(context, enemy, x, y, Aim(context, x, y), step.Row.Speed, step.Row);
            if (shot != null)
            {
                shot.TargetY = context.Field.CamY;
            }
        }

        public static void HomingShot(CombatContext context, Enemy enemy, ref BossStep step)
        {
            Origin(enemy, step.Muzzle, out var x, out var y);
            Shot(context, enemy, x, y, Aim(context, x, y), step.Row.Speed, step.Row);
        }

        public static void DropMark(CombatContext context, Enemy enemy, BossSteps steps, ref BossStep step)
        {
            var row = step.Row;
            var player = context.PlayerState;
            DivisionBossTelegraphs.Zone(context, player.X, player.Y, row.BlastRadius, row.TelegraphSeconds);
            steps.Add(row.TelegraphSeconds, BossStepType.DropBlast, row, step.Muzzle, step.Enraged, step.Index,
                player.X, player.Y, 0f, 0f);
        }

        public static void DropBlast(CombatContext context, Enemy enemy, DamageSystem damage, ref BossStep step)
        {
            var row = step.Row;
            var x = step.A;
            var y = step.B;
            if (context.Over == false && damage.ElpisHittable()
                && CombatCollision.TouchesElpis(context, x, y, row.BlastRadius))
            {
                damage.HitPlayer(PlayerHitType.Shot, false, SkillStatus.AttackScale(enemy));
            }
            Ring(context, enemy, x, y, row.BurstCount, (float)(RandomUtil.Value * Tau), row.BurstSpeed,
                row.SplitRadius, row.LifeSeconds, row.SecondSpriteType);
        }

        public static void Ring(CombatContext context, Enemy enemy, float x, float y, int count, float start,
            float speed, float radius, float life, EnemyShotSpriteType sprite)
        {
            for(int k = 0; k < count; ++k)
            {
                if (Shot(context, enemy, x, y, start + Tau * k / count, speed, radius, life, sprite) == null)
                {
                    return;
                }
            }
        }
    }
}
