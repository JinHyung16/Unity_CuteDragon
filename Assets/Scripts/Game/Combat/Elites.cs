using System;
using Game.Core;
using Game.DataLoader;
using Game.Utility;

namespace Game.Combat
{
    public static class Elites
    {
        private const float MoveVisualBehind = 1.1f;

        private const float MoveVisualScale = 0.35f;

        public static void Assign(Enemy enemy, EliteDivisionBossData row)
        {
            var sequence = GameRoot.Instance.EliteDivisionBossSequenceDataContainer.Sequence(row.EnemyType);
            enemy.Elite = new EliteState
            {
                Row = row,
                Cooldown = row.FirstCooldownMin + (float)RandomUtil.Value * row.FirstCooldownRange,
                PatternIndex = (int)(RandomUtil.Value * sequence.Count),
            };
            enemy.Shoot = false;
        }

        public static void Tick(CombatContext context, Enemy enemy, DamageSystem damage, float dt)
        {
            var state = enemy.Elite;
            BossPresence.Tick(context, enemy);
            BossQueue.Run(context, enemy, damage, state.Steps, dt);
            if (enemy.Dead)
            {
                return;
            }
            state.MoveFxT -= dt;
            if (state.MoveFxT <= 0f && state.Row.MoveVisualSeconds > 0f)
            {
                state.MoveFxT = state.Row.MoveVisualSeconds;
                SkillEffects.FoeStrike(context, state.Row.MoveVisualPath, ColorType.SkillGreen, enemy.X,
                    enemy.Y - enemy.R * MoveVisualBehind, (float)(Math.PI * -0.5d), enemy.R * MoveVisualScale);
            }
            if (state.Move.Active)
            {
                var warning = state.Move.Phase == BossMovePhaseType.Warn;
                BossMoves.Tick(context, enemy, damage, state.Move, dt);
                if (warning && state.Move.Active && state.Move.Phase == BossMovePhaseType.Approach)
                {
                    enemy.StrikeCount++;
                }
                return;
            }
            if (state.BeamT > 0f)
            {
                TickBeam(enemy, state, dt);
                return;
            }
            if (state.SweepPhase != EliteSweepPhaseType.None)
            {
                TickSweep(context, enemy, state, dt);
                return;
            }
            if (state.Busy)
            {
                return;
            }

            if (ElpisUltimate.AttackHeld(context, enemy))
            {
                return;
            }
            state.Cooldown -= dt * context.EnemyRules.DifficultyBossFireRateMul;
            if (state.Cooldown > 0f)
            {
                return;
            }
            var sequence = GameRoot.Instance.EliteDivisionBossSequenceDataContainer.Sequence(state.Row.EnemyType);
            var pattern = sequence[state.PatternIndex % sequence.Count].ElitePatternType;
            if (Plants(pattern) && BossHover.Moving(enemy))
            {
                return;
            }
            state.PatternIndex++;
            state.Cooldown = state.Row.CycleSeconds;
            Start(context, enemy, state, pattern);
        }

        private static bool Plants(ElitePatternType pattern)
        {
            switch (pattern)
            {
                case ElitePatternType.Ram:
                case ElitePatternType.Dash:
                case ElitePatternType.Sweep:
                case ElitePatternType.Beam:
                case ElitePatternType.WingBolt:
                case ElitePatternType.EyeShot:
                    return true;
                default:
                    return false;
            }
        }

        private static void Start(CombatContext context, Enemy enemy, EliteState state, ElitePatternType pattern)
        {
            var patterns = GameRoot.Instance.EliteDivisionBossPatternDataContainer;
            if (pattern != ElitePatternType.Ram && pattern != ElitePatternType.Dash && pattern != ElitePatternType.Beam
                && pattern != ElitePatternType.WingBolt)
            {
                enemy.ShotCount++;
            }
            switch (pattern)
            {
                case ElitePatternType.Fan:
                    BossShots.Fan(context, enemy, state.Steps, patterns.Of(pattern), false, DivisionBossMuzzleType.Core);
                    return;
                case ElitePatternType.DropBurst:
                    BossShots.Volley(state.Steps, BossStepType.DropMark, patterns.Of(pattern), false,
                        DivisionBossMuzzleType.Core);
                    return;
                case ElitePatternType.Ram:
                    BossMoves.Start(context, enemy, state.Move, BossMoveType.Ram, false, state.Row.PrimaryColor,
                        state.Row.PrimaryColor);
                    return;
                case ElitePatternType.Dash:
                    BossMoves.StartDash(context, enemy, state.Move, state.Row.PrimaryColor, state.Row.DashChainCount);
                    return;
                case ElitePatternType.Sweep:
                    StartSweep(context, enemy, state, patterns.Of(pattern));
                    return;
                case ElitePatternType.AimedBurst:
                    BossShots.AimedBurst(state.Steps, patterns.Of(pattern), false, DivisionBossMuzzleType.Core);
                    return;
                case ElitePatternType.CrossSlash:
                    CrossSlash(context, enemy, patterns.Of(pattern));
                    return;
                case ElitePatternType.Beam:
                    Beam(context, enemy, state, patterns.Of(pattern));
                    return;
                case ElitePatternType.WingBolt:
                    WingBolt(context, enemy, state, patterns.Of(pattern));
                    return;
                case ElitePatternType.PoisonDust:
                    PoisonDust(state, patterns.Of(pattern));
                    return;
                case ElitePatternType.EyeShot:
                    EyeShot(context, enemy, state, patterns.Of(pattern));
                    return;
                case ElitePatternType.EmberShake:
                    EmberShake(context, enemy, state, patterns.Of(pattern));
                    return;
                case ElitePatternType.Ring:
                    BossShots.Ring(state.Steps, patterns.Of(pattern), false, DivisionBossMuzzleType.Core);
                    return;
                case ElitePatternType.Spiral:
                    EliteShots.Spiral(context, enemy, state.Steps, patterns.Of(pattern));
                    return;
                case ElitePatternType.ZigZag:
                    BossShots.ZigZag(state.Steps, patterns.Of(pattern), false, DivisionBossMuzzleType.Core);
                    return;
                case ElitePatternType.Homing:
                case ElitePatternType.MissileV:
                    BossShots.Fan(context, enemy, state.Steps, patterns.Of(pattern), false, DivisionBossMuzzleType.Core);
                    return;
                case ElitePatternType.SplitBall:
                    EliteShots.Waves(state.Steps, BossStepType.SplitBall, patterns.Of(pattern), 0f, 0f);
                    return;
                case ElitePatternType.ScatterRain:
                    EliteShots.Waves(state.Steps, BossStepType.ScatterWave, patterns.Of(pattern), 0f, 0f);
                    return;
                case ElitePatternType.WhipArc:
                    EliteShots.WhipArc(state.Steps, patterns.Of(pattern));
                    return;
                case ElitePatternType.FlowerBundle:
                    EliteShots.Waves(state.Steps, BossStepType.FlowerWave, patterns.Of(pattern), 0f, 0f);
                    return;
                case ElitePatternType.HoleRing:
                    EliteShots.HoleRing(context, enemy, state.Steps, patterns.Of(pattern));
                    return;
                case ElitePatternType.WaveStream:
                    EliteShots.Waves(state.Steps, BossStepType.FanWave, patterns.Of(pattern), BossShots.Down, 0f);
                    return;
                case ElitePatternType.TimeBomb:
                    EliteShots.Waves(state.Steps, BossStepType.TimeBombWave, patterns.Of(pattern), 0f, 0f);
                    return;
                case ElitePatternType.StallShot:
                    EliteShots.Waves(state.Steps, BossStepType.StallWave, patterns.Of(pattern), 0f, 0f);
                    return;
                case ElitePatternType.TwinScatter:
                    EliteShots.Waves(state.Steps, BossStepType.TwinScatterWave, patterns.Of(pattern), 0f, 0f);
                    return;
            }
        }

        private static void PoisonDust(EliteState state, EliteDivisionBossPatternData row)
        {
            var waves = BossShots.Waves(row, false);
            for(int w = 0; w < waves; ++w)
            {
                state.Steps.Add(row.WaveGap * w, BossStepType.FanWave, row, DivisionBossMuzzleType.Core, false, w,
                    (float)(Math.PI * 0.5d), 0f, 0f, 0f);
            }
        }

        private static void EmberShake(CombatContext context, Enemy enemy, EliteState state, EliteDivisionBossPatternData row)
        {
            var offset = enemy.R * row.ArmRadiusMultiplier;
            SkillEffects.FoeStrike(context, row.VisualPath, ColorType.PublicElementFire, enemy.X, enemy.Y,
                (float)(Math.PI * 0.5d), enemy.R);
            var waves = BossShots.Waves(row, false);
            for(int w = 0; w < waves; ++w)
            {
                state.Steps.Add(row.WaveGap * w, BossStepType.EmberWave, row, DivisionBossMuzzleType.Core, false, w,
                    -offset, 0f, 0f, 0f);
                state.Steps.Add(row.WaveGap * w, BossStepType.EmberWave, row, DivisionBossMuzzleType.Core, false, w,
                    offset, 0f, 0f, 0f);
            }
        }

        private static void EyeShot(CombatContext context, Enemy enemy, EliteState state, EliteDivisionBossPatternData row)
        {
            var offset = enemy.R * row.ArmRadiusMultiplier;
            BossShots.Hold(enemy, row.TelegraphSeconds);
            SkillEffects.FoeStrike(context, row.VisualPath, ColorType.PublicEnemyWarn, enemy.X, enemy.Y,
                (float)(Math.PI * 0.5d), enemy.R);
            state.Steps.Add(row.TelegraphSeconds, BossStepType.EyeShot, row, DivisionBossMuzzleType.Core, false, 0,
                -offset, 0f, 0f, 0f);
            state.Steps.Add(row.TelegraphSeconds, BossStepType.EyeShot, row, DivisionBossMuzzleType.Core, false, 1,
                offset, 0f, 0f, 0f);
        }

        private static void Beam(CombatContext context, Enemy enemy, EliteState state, EliteDivisionBossPatternData row)
        {
            if (EnemyMouths.TryGet(enemy.PrefabPath, out var mouthX, out var mouthY) == false)
            {
                Log.Error($"[Elites] '{enemy.PrefabPath}' 프리팹에 입 자리(CharacterMouthVisual)가 없어 광선을 못 쏜다");
                return;
            }
            var x = enemy.X + mouthX * enemy.R;
            var y = enemy.Y + mouthY * enemy.R;
            var beam = DivisionBossBeams.Cast(context, enemy);
            beam.HasAbsoluteOrigin = true;
            beam.OriginX = x;
            beam.OriginY = y;
            beam.AngleMode = DivisionBossBeamAngleType.Fixed;
            beam.Angle = BossShots.Aim(context, x, y);
            beam.Warn = row.TelegraphSeconds;
            beam.Duration = BossShots.Duration(row, false);
            beam.Width = row.Radius * 2f;
            beam.LinePath = enemy.Elite.Row.BeamLinePath;
            BossBeams.Tint(beam, row.BeamColor, row.BeamCoreColor);
            BossShots.Hold(enemy, beam.Warn + beam.Duration);
            state.BeamWarnT = beam.Warn;
            state.BeamT = beam.Warn + beam.Duration;
        }

        private static void WingBolt(CombatContext context, Enemy enemy, EliteState state, EliteDivisionBossPatternData row)
        {
            var offset = enemy.R * row.ArmRadiusMultiplier;
            var duration = BossShots.Duration(row, false);
            for(int side = -1; side <= 1; side += 2)
            {
                var beam = DivisionBossBeams.Cast(context, enemy);
                beam.HasAbsoluteOrigin = true;
                beam.OriginX = enemy.X + offset * side;
                beam.OriginY = enemy.Y;
                beam.AngleMode = DivisionBossBeamAngleType.Fixed;
                beam.Angle = (float)(Math.PI * 0.5d);
                beam.Warn = row.TelegraphSeconds;
                beam.Duration = duration;
                beam.Width = row.Radius * 2f;
                beam.LinePath = state.Row.BeamLinePath;
                BossBeams.Tint(beam, row.BeamColor, row.BeamCoreColor);
            }
            BossShots.Hold(enemy, row.TelegraphSeconds + duration);
            state.BeamWarnT = row.TelegraphSeconds;
            state.BeamT = row.TelegraphSeconds + duration;
        }

        private static void TickBeam(Enemy enemy, EliteState state, float dt)
        {
            state.BeamT -= dt;
            if (state.BeamWarnT <= 0f)
            {
                return;
            }
            state.BeamWarnT -= dt;
            if (state.BeamWarnT <= 0f)
            {
                enemy.ShotCount++;
            }
        }

        private static void CrossSlash(CombatContext context, Enemy enemy, EliteDivisionBossPatternData row)
        {
            var player = context.PlayerState;
            var aim = (float)Math.Atan2(player.Y - enemy.Y, player.X - enemy.X);
            var front = enemy.R + row.Radius * 2f;
            var arm = enemy.R * row.ArmRadiusMultiplier;
            var centerX = enemy.X + (float)Math.Cos(aim) * (front + arm);
            var centerY = enemy.Y + (float)Math.Sin(aim) * (front + arm);
            BossShots.Shot(context, enemy, centerX, centerY, aim, row.Speed, row);
            var count = BossShots.Count(row, false);
            for(int quarter = 0; quarter < 4; ++quarter)
            {
                var armAngle = aim + (float)(Math.PI * 0.25d + Math.PI * 0.5d * quarter);
                for(int k = 1; k <= count; ++k)
                {
                    var d = arm * k / count;
                    BossShots.Shot(context, enemy, centerX + (float)Math.Cos(armAngle) * d,
                        centerY + (float)Math.Sin(armAngle) * d, aim, row.Speed, row);
                }
            }
        }

        private static void StartSweep(CombatContext context, Enemy enemy, EliteState state, EliteDivisionBossPatternData row)
        {
            var camX = context.Field.CamX;
            var reach = CombatContext.ViewW * 0.5f - enemy.R;
            var side = context.PlayerState.X < camX ? 1f : -1f;
            state.SweepRow = row;
            state.SweepPhase = EliteSweepPhaseType.Approach;
            state.SweepWarned = false;
            state.SweepT = 0f;
            state.SweepShotT = 0f;
            state.SweepFromX = enemy.X;
            state.SweepEdgeX = camX + side * reach;
            state.SweepToX = camX - side * reach;
            enemy.LaserFreezeT = BossMoves.FreezeHeld;
        }

        private static void TickSweep(CombatContext context, Enemy enemy, EliteState state, float dt)
        {
            var row = state.SweepRow;
            state.SweepT += dt;
            enemy.LaserFreezeT = BossMoves.FreezeHeld;
            if (state.SweepPhase == EliteSweepPhaseType.Approach)
            {
                var k = row.QueueGap > 0f ? Math.Min(1f, state.SweepT / row.QueueGap) : 1f;
                enemy.X = state.SweepFromX + (state.SweepEdgeX - state.SweepFromX) * k * (2f - k);
                if (k >= 1f && state.SweepWarned == false)
                {
                    state.SweepWarned = true;
                    DivisionBossTelegraphs.Add(context, enemy.X, enemy.Y, state.SweepToX, enemy.Y, enemy.R * 2f, row.TelegraphSeconds);
                }
                if (state.SweepT < row.QueueGap + row.TelegraphSeconds)
                {
                    return;
                }
                state.SweepPhase = EliteSweepPhaseType.Cross;
                state.SweepT = 0f;
                return;
            }

            var u = row.DurationSeconds > 0f ? Math.Min(1f, state.SweepT / row.DurationSeconds) : 1f;
            enemy.X = state.SweepEdgeX + (state.SweepToX - state.SweepEdgeX) * u;
            while (state.SweepShotT <= state.SweepT && state.SweepShotT < row.DurationSeconds)
            {
                BossShots.Shot(context, enemy, enemy.X, enemy.Y, BossShots.Down, row.Speed, row);
                state.SweepShotT += Math.Max(0.01f, row.WaveGap);
            }
            if (u < 1f)
            {
                return;
            }
            state.SweepPhase = EliteSweepPhaseType.None;
            enemy.LaserFreezeT = 0f;
        }
    }
}
