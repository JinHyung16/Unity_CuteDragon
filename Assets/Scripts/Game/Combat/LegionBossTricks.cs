using System;
using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using Game.Utility;

namespace Game.Combat
{
    public enum LegionBossTrickType
    {
        Stream,
        Spiral,
        Wall,
        Sky,
        Crystal,
        Embers,
    }

    public class LegionBossEmber
    {
        public EnemyShot Shot;

        public readonly List<float> FireXList = new List<float>(4);

        public readonly List<float> FireYList = new List<float>(4);

        public readonly List<float> LitList = new List<float>(4);

        public float SpreadT;

        public readonly List<CombatFlipbook> FireFxList = new List<CombatFlipbook>(4);
    }

    public class LegionBossTrick
    {
        public LegionBossTrickType Type;

        public LegionBossPatternData Row;

        public DivisionBossMuzzleType Muzzle;

        public bool Enraged;

        public bool Phantoms;

        public float Age;

        public float Total;

        public float Next;

        public float NextRight;

        public int Index;

        public float Dir;

        public float Angle;

        public bool Turned;

        public bool Swapped;

        public bool Spawned;

        public DivisionBossBeam Beam;

        public DivisionBossBeam Bent;

        public EnemyShot Target;

        public readonly List<EnemyShot> ShotList = new List<EnemyShot>(8);

        public readonly List<LegionBossEmber> EmberList = new List<LegionBossEmber>(4);
    }

    public static class LegionBossTricks
    {
        public static void Tick(CombatContext context, Enemy enemy, DamageSystem damage, LegionBossState state, float dt)
        {
            TickDream(context, enemy, state, dt);
            for(int i = state.TrickList.Count - 1; i >= 0; --i)
            {
                var trick = state.TrickList[i];
                trick.Age += dt;
                var done = false;
                switch (trick.Type)
                {
                    case LegionBossTrickType.Stream:
                        done = TickStream(context, enemy, state, trick);
                        break;
                    case LegionBossTrickType.Spiral:
                        done = TickSpiral(context, enemy, trick);
                        break;
                    case LegionBossTrickType.Wall:
                        done = TickWall(context, enemy, trick);
                        break;
                    case LegionBossTrickType.Sky:
                        done = TickSky(context, enemy, trick);
                        break;
                    case LegionBossTrickType.Crystal:
                        done = TickCrystal(context, enemy, trick);
                        break;
                    case LegionBossTrickType.Embers:
                        done = TickEmbers(context, damage, trick, dt);
                        break;
                }
                if (done || enemy.Dead)
                {
                    Finish(trick);
                    state.TrickList.RemoveAt(i);
                }
            }
        }

        public static void Clear(LegionBossState state)
        {
            for(int i = 0; i < state.TrickList.Count; ++i)
            {
                Finish(state.TrickList[i]);
            }
            state.TrickList.Clear();
            for(int i = 0; i < state.DreamList.Count; ++i)
            {
                state.DreamList[i].Removed = true;
            }
            state.DreamList.Clear();
            state.DreamRespawnList.Clear();
        }

        private static void Finish(LegionBossTrick trick)
        {
            for(int i = 0; i < trick.ShotList.Count; ++i)
            {
                if (trick.Type == LegionBossTrickType.Crystal || trick.Type == LegionBossTrickType.Embers)
                {
                    trick.ShotList[i].Removed = true;
                }
            }
            for(int i = 0; i < trick.EmberList.Count; ++i)
            {
                trick.EmberList[i].Shot.Removed = true;
                Douse(trick.EmberList[i]);
            }
        }

        private static void Douse(LegionBossEmber ember)
        {
            for(int i = 0; i < ember.FireFxList.Count; ++i)
            {
                ember.FireFxList[i].Done = true;
            }
            ember.FireFxList.Clear();
        }

        private static float Top(CombatContext context)
        {
            return context.Field.CamY - CombatContext.VisibleHeight * 0.5f;
        }

        private static float Left(CombatContext context)
        {
            return context.Field.CamX - CombatContext.VisibleWidth * 0.5f;
        }

        private static LegionBossTrick Add(LegionBossState state, LegionBossTrickType type, LegionBossPatternData row,
            DivisionBossMuzzleType muzzle, bool enraged, float total)
        {
            var trick = new LegionBossTrick
            {
                Type = type,
                Row = row,
                Muzzle = muzzle,
                Enraged = enraged,
                Total = total,
            };
            state.TrickList.Add(trick);
            return trick;
        }

        private static void Fan(CombatContext context, Enemy enemy, LegionBossPatternData row, bool enraged, float x,
            float y, int count)
        {
            for(int k = 0; k < count; ++k)
            {
                BossShots.Shot(context, enemy, x, y, BossShots.Down + BossShots.Spread(k, count, row.Spread), row.Speed,
                    row);
            }
        }

        public static void StallShot(CombatContext context, Enemy enemy, LegionBossPatternData row, bool enraged,
            DivisionBossMuzzleType muzzle)
        {
            BossShots.Origin(enemy, muzzle, out var x, out var y);
            var aim = BossShots.Aim(context, x, y);
            var count = BossShots.Count(row, enraged);
            var stopY = Top(context) + CombatContext.VisibleHeight * row.BodyBottomFraction;
            var wait = 0f;
            for(int k = 0; k < count; ++k)
            {
                var vy = (float)Math.Sin(aim + BossShots.Spread(k, count, row.Spread)) * row.Speed;
                if (vy > 0f && stopY > y)
                {
                    wait = Math.Max(wait, (stopY - y) / vy);
                }
            }
            for(int k = 0; k < count; ++k)
            {
                var angle = aim + BossShots.Spread(k, count, row.Spread);
                var shot = BossShots.Shot(context, enemy, x, y, angle, row.Speed, row);
                if (shot == null)
                {
                    return;
                }
                if (shot.Vy <= 0f || stopY <= y)
                {
                    continue;
                }
                var t = (stopY - y) / shot.Vy;
                shot.StopX = x + shot.Vx * t;
                shot.StopY = stopY;
                shot.LaunchT = wait + row.FuseSeconds;
                shot.LaunchVx = (float)Math.Cos(angle) * row.BurstSpeed;
                shot.LaunchVy = (float)Math.Sin(angle) * row.BurstSpeed;
            }
        }

        public static float WaveStream(CombatContext context, Enemy enemy, LegionBossState state, LegionBossPatternData row,
            bool enraged, DivisionBossMuzzleType muzzle, bool phantoms)
        {
            var total = BossShots.Duration(row, enraged);
            AddStream(state, row, enraged, muzzle, phantoms, total);
            return total;
        }

        private static LegionBossTrick AddStream(LegionBossState state, LegionBossPatternData row, bool enraged,
            DivisionBossMuzzleType muzzle, bool phantoms, float total)
        {
            var trick = Add(state, LegionBossTrickType.Stream, row, muzzle, enraged, total);
            trick.Phantoms = phantoms;
            return trick;
        }

        private static bool TickStream(CombatContext context, Enemy enemy, LegionBossState state, LegionBossTrick trick)
        {
            var row = trick.Row;
            while (trick.Next <= trick.Age && trick.Age <= trick.Total)
            {
                trick.Next += row.QueueGap;
                BossShots.Origin(enemy, trick.Muzzle, out var x, out var y);
                var count = BossShots.Count(row, trick.Enraged);
                Fan(context, enemy, row, trick.Enraged, x, y, count);
                if (trick.Phantoms == false)
                {
                    continue;
                }
                for(int i = 0; i < state.DreamList.Count; ++i)
                {
                    var phantom = state.DreamList[i];
                    if (phantom.Removed == false)
                    {
                        Fan(context, enemy, row, trick.Enraged, phantom.X, phantom.Y, Math.Max(1, count / 2));
                    }
                }
            }
            return trick.Age > trick.Total;
        }

        public static float FalseDream(CombatContext context, Enemy enemy, LegionBossState state, LegionBossPatternData row,
            bool enraged, DivisionBossMuzzleType muzzle)
        {
            var stream = GameRoot.Instance.LegionBossPatternDataContainer.Of(LegionBossPatternType.WaveStream);
            if (state.DreamList.Count == 0 && state.DreamRespawnList.Count == 0)
            {
                state.DreamRow = row;
                for(int n = 0; n < row.Count; ++n)
                {
                    SpawnPhantom(context, enemy, state, n);
                }
            }
            state.DreamLifeT = row.PhantomLifeSeconds;
            var total = row.TelegraphSeconds + BossShots.Duration(stream, enraged);
            var trick = AddStream(state, stream, enraged, muzzle, true, total);
            trick.Next = row.TelegraphSeconds;
            BossShots.Hold(enemy, total);
            return total;
        }

        private static void SpawnPhantom(CombatContext context, Enemy enemy, LegionBossState state, int slot)
        {
            var row = state.DreamRow;
            var side = slot % 2 == 0 ? -1f : 1f;
            var reach = enemy.R + row.Radius * 2f * (1 + slot / 2);
            var half = CombatContext.VisibleWidth * 0.5f - row.Radius;
            var x = Math.Max(context.Field.CamX - half, Math.Min(context.Field.CamX + half, enemy.X + side * reach));
            var shot = BossShots.Shot(context, enemy, x, enemy.Y, BossShots.Down, 0f, row.Radius, row.PhantomLifeSeconds + 1f,
                row.SpriteType);
            if (shot == null)
            {
                return;
            }
            shot.HitsLeft = 1;
            shot.DamageScale = 0f;
            shot.ArtPath = row.ArtPath;
            shot.Hidden = true;
            shot.Group = slot + 1;
            state.DreamList.Add(shot);
        }

        private static void TickDream(CombatContext context, Enemy enemy, LegionBossState state, float dt)
        {
            if (state.DreamList.Count == 0 && state.DreamRespawnList.Count == 0)
            {
                return;
            }
            state.DreamLifeT -= dt;
            if (state.DreamLifeT <= 0f || enemy.Dead)
            {
                for(int i = 0; i < state.DreamList.Count; ++i)
                {
                    state.DreamList[i].Removed = true;
                }
                state.DreamList.Clear();
                state.DreamRespawnList.Clear();
                return;
            }
            for(int i = state.DreamList.Count - 1; i >= 0; --i)
            {
                if (state.DreamList[i].Removed)
                {
                    var row = state.DreamRow;
                    CombatFx.AddFlipbook(context, row.ScatterArtPath, state.DreamList[i].X, state.DreamList[i].Y,
                        row.Radius * row.ScatterScale, row.FlipbookFramesPerSecond, false, 0f, ColorType.Pink, 1f, false);
                    state.DreamRespawnList.Add(row.PhantomRespawnSeconds);
                    state.DreamSlotList.Add(state.DreamList[i].Group - 1);
                    state.DreamList.RemoveAt(i);
                }
            }
            for(int i = state.DreamRespawnList.Count - 1; i >= 0; --i)
            {
                state.DreamRespawnList[i] -= dt;
                if (state.DreamRespawnList[i] > 0f)
                {
                    continue;
                }
                var slot = state.DreamSlotList[i];
                state.DreamRespawnList.RemoveAt(i);
                state.DreamSlotList.RemoveAt(i);
                SpawnPhantom(context, enemy, state, slot);
            }
        }

        public static float ThunderTriple(CombatContext context, Enemy enemy, LegionBossPatternData row, bool enraged,
            DivisionBossMuzzleType muzzle)
        {
            var boss = LegionBossCombat.Data(enemy);
            var count = BossShots.Count(row, enraged);
            var half = CombatContext.VisibleWidth * 0.5f - row.Radius;
            var top = Top(context) - row.Radius;
            var total = 0f;
            for(int i = 0; i < count; ++i)
            {
                var step = (i + 1) / 2 * (i % 2 == 1 ? -1f : 1f);
                var x = context.PlayerState.X + step * row.StripSpacing;
                x = Math.Max(context.Field.CamX - half, Math.Min(context.Field.CamX + half, x));
                var beam = DivisionBossBeams.Cast(context, enemy);
                beam.HasAbsoluteOrigin = true;
                beam.OriginX = x;
                beam.OriginY = top;
                beam.AngleMode = DivisionBossBeamAngleType.Fixed;
                beam.Angle = BossShots.Down;
                beam.ToBottom = true;
                beam.Warn = row.TelegraphSeconds + row.StripBeatSeconds * i;
                beam.Duration = BossShots.Duration(row, enraged);
                beam.Width = row.Radius * 2f;
                BossBeams.Tint(beam, boss.PrimaryColor, boss.SecondColor);
                total = beam.Warn + beam.Duration;
            }
            BossShots.Hold(enemy, total);
            return total;
        }

        public static float FrenzySpiral(CombatContext context, Enemy enemy, LegionBossState state,
            LegionBossPatternData row, bool enraged, DivisionBossMuzzleType muzzle)
        {
            var total = BossShots.Duration(row, enraged);
            var trick = Add(state, LegionBossTrickType.Spiral, row, muzzle, enraged, total);
            BossShots.Origin(enemy, muzzle, out var x, out var y);
            trick.Angle = BossShots.Aim(context, x, y);
            trick.Dir = RandomUtil.Value < 0.5d ? -1f : 1f;
            return total;
        }

        private static bool TickSpiral(CombatContext context, Enemy enemy, LegionBossTrick trick)
        {
            var row = trick.Row;
            if (trick.Turned == false && trick.Age >= row.SpiralReverseSeconds + row.SpiralShakeSeconds)
            {
                trick.Turned = true;
                trick.Dir = -trick.Dir;
            }
            if (trick.Turned == false && trick.Age >= row.SpiralReverseSeconds)
            {
                if (trick.Spawned == false)
                {
                    trick.Spawned = true;
                    CombatFx.Shake(context, CombatShakeType.EnemyPulse);
                }
                trick.Next = Math.Max(trick.Next, trick.Age);
                return false;
            }
            while (trick.Next <= trick.Age && trick.Age <= trick.Total)
            {
                trick.Next += row.QueueGap;
                trick.Angle += trick.Dir * row.AngleStep;
                BossShots.Origin(enemy, trick.Muzzle, out var x, out var y);
                var arms = BossShots.Count(row, trick.Enraged) + (trick.Turned ? row.SpiralArmGain : 0);
                for(int a = 0; a < arms; ++a)
                {
                    BossShots.Shot(context, enemy, x, y, trick.Angle + BossShots.Tau * a / arms, row.Speed, row);
                }
            }
            return trick.Age > trick.Total;
        }

        public static float SandWall(CombatContext context, Enemy enemy, LegionBossState state, LegionBossPatternData row,
            bool enraged, DivisionBossMuzzleType muzzle)
        {
            var total = row.TelegraphSeconds + row.WallAdvanceSeconds + row.WallRetreatSeconds + BossShots.Duration(row, enraged);
            var trick = Add(state, LegionBossTrickType.Wall, row, muzzle, enraged, total);
            var left = Left(context);
            var top = Top(context);
            var reach = row.WallInwardDistance + (enraged ? row.WallEnrageExtraDistance : 0f);
            for(int s = 0; s < row.WallCount; ++s)
            {
                var side = s % 2 == 0 ? -1f : 1f;
                var stopX = side < 0f ? left + reach : left + CombatContext.VisibleWidth - reach;
                DivisionBossTelegraphs.Add(context, stopX, top, stopX, top + CombatContext.VisibleHeight,
                    row.Radius * 2f, row.TelegraphSeconds);
            }
            BossShots.Hold(enemy, row.TelegraphSeconds);
            return total;
        }

        private static bool TickWall(CombatContext context, Enemy enemy, LegionBossTrick trick)
        {
            var row = trick.Row;
            if (trick.Spawned == false && trick.Age >= row.TelegraphSeconds)
            {
                trick.Spawned = true;
                var left = Left(context);
                var top = Top(context);
                var reach = row.WallInwardDistance + (trick.Enraged ? row.WallEnrageExtraDistance : 0f);
                var spacing = CombatContext.VisibleHeight / row.Count;
                var radius = Math.Max(row.Radius, spacing * 0.5f);
                var speed = reach / row.WallAdvanceSeconds;
                var stay = BossShots.Duration(row, trick.Enraged);
                for(int s = 0; s < row.WallCount; ++s)
                {
                    var side = s % 2 == 0 ? -1f : 1f;
                    var startX = side < 0f ? left - radius : left + CombatContext.VisibleWidth + radius;
                    var stopX = side < 0f ? left + reach : left + CombatContext.VisibleWidth - reach;
                    for(int j = 0; j < row.Count; ++j)
                    {
                        var y = top + spacing * (j + 0.5f);
                        var shot = BossShots.Shot(context, enemy, startX, y, side < 0f ? 0f : (float)Math.PI, speed, radius,
                            row.WallAdvanceSeconds + row.WallRetreatSeconds + stay + 1f, row.SpriteType);
                        if (shot == null)
                        {
                            return true;
                        }
                        shot.Margin = radius * 4f;
                        shot.StopX = stopX;
                        shot.StopY = y;
                        shot.LaunchT = row.WallAdvanceSeconds + stay;
                        shot.LaunchVx = -side * reach / row.WallRetreatSeconds;
                        shot.LaunchVy = 0f;
                    }
                }
            }
            return trick.Age > trick.Total;
        }

        public static float SplitSky(CombatContext context, Enemy enemy, LegionBossState state, LegionBossPatternData row,
            bool enraged, DivisionBossMuzzleType muzzle)
        {
            var total = row.TelegraphSeconds + BossShots.Duration(row, enraged);
            var trick = Add(state, LegionBossTrickType.Sky, row, muzzle, enraged, total);
            trick.Next = row.TelegraphSeconds;
            trick.NextRight = row.TelegraphSeconds;
            DivisionBossTelegraphs.Add(context, context.Field.CamX, Top(context), context.Field.CamX,
                Top(context) + CombatContext.VisibleHeight, row.RiftWidth, row.TelegraphSeconds);
            return total;
        }

        private static bool TickSky(CombatContext context, Enemy enemy, LegionBossTrick trick)
        {
            var row = trick.Row;
            if (trick.Swapped == false && trick.Age >= row.TelegraphSeconds + row.RiftSwapSeconds)
            {
                trick.Swapped = true;
            }
            var slowGap = row.RiftLeftBeatSeconds;
            var fastGap = row.RiftRightBeatSeconds;
            var leftGap = trick.Swapped ? fastGap : slowGap;
            var rightGap = trick.Swapped ? slowGap : fastGap;
            var leftSpeed = trick.Swapped ? row.RiftRightSpeed : row.RiftLeftSpeed;
            var rightSpeed = trick.Swapped ? row.RiftLeftSpeed : row.RiftRightSpeed;
            while (trick.Next <= trick.Age && trick.Age <= trick.Total)
            {
                trick.Next += leftGap;
                SkyRow(context, enemy, trick, -1f, leftSpeed);
            }
            while (trick.NextRight <= trick.Age && trick.Age <= trick.Total)
            {
                trick.NextRight += rightGap;
                SkyRow(context, enemy, trick, 1f, rightSpeed);
            }
            return trick.Age > trick.Total;
        }

        private static void SkyRow(CombatContext context, Enemy enemy, LegionBossTrick trick, float side, float speed)
        {
            var row = trick.Row;
            var half = row.RiftWidth * 0.5f + row.Radius;
            var span = CombatContext.VisibleWidth * 0.5f - half - row.Radius;
            var centerX = context.Field.CamX + side * half;
            var y = Top(context) + row.Radius;
            var count = BossShots.Count(row, trick.Enraged);
            for(int k = 0; k < count; ++k)
            {
                var x = centerX + side * (k + (float)RandomUtil.Value) / count * span;
                if (BossShots.Shot(context, enemy, x, y, BossShots.Down, speed, row) == null)
                {
                    return;
                }
            }
        }

        public static float CrystalReflect(CombatContext context, Enemy enemy, LegionBossState state,
            LegionBossPatternData row, bool enraged, DivisionBossMuzzleType muzzle)
        {
            var beamRow = GameRoot.Instance.LegionBossBeamDataContainer.Of(LegionBossPatternType.CrystalReflect);
            var boss = LegionBossCombat.Data(enemy);
            var warn = beamRow.WarnSeconds;
            var duration = BossBeams.Duration(beamRow, enraged);
            var total = warn + duration;
            var trick = Add(state, LegionBossTrickType.Crystal, row, muzzle, enraged, total);
            var half = CombatContext.VisibleWidth * 0.5f - row.Radius;
            for(int n = 0; n < row.Count; ++n)
            {
                var side = n % 2 == 0 ? -1f : 1f;
                var reach = enemy.R + row.Radius * 2f * (1 + n / 2);
                var x = Math.Max(context.Field.CamX - half, Math.Min(context.Field.CamX + half, enemy.X + side * reach));
                var shot = BossShots.Shot(context, enemy, x, enemy.Y + enemy.R, BossShots.Down, 0f, row.Radius, total + 1f,
                    row.SpriteType);
                if (shot == null)
                {
                    break;
                }
                shot.HitsLeft = row.HitsToBreak;
                shot.DamageScale = 0f;
                shot.ArtPath = row.ArtPath;
                shot.ArtRgb = ColorHelper.ToRgb(ColorType.ErodeViolet);
                trick.ShotList.Add(shot);
            }
            BossShots.Origin(enemy, muzzle, out var ox, out var oy);
            var player = context.PlayerState;
            var farSide = player.X >= context.Field.CamX ? -1f : 1f;
            EnemyShot target = null;
            for(int n = 0; n < trick.ShotList.Count; ++n)
            {
                var shot = trick.ShotList[n];
                if (target == null || (shot.X - context.Field.CamX) * farSide > (target.X - context.Field.CamX) * farSide)
                {
                    target = shot;
                }
            }
            trick.Target = target;
            var aim = target != null ? (float)Math.Atan2(target.Y - oy, target.X - ox) : BossShots.Aim(context, ox, oy);
            trick.Beam = CrystalBeam(context, enemy, beamRow, enraged, boss, ox, oy, aim, warn, duration);
            if (target != null)
            {
                trick.Beam.Length = (float)Math.Sqrt((target.X - ox) * (target.X - ox) + (target.Y - oy) * (target.Y - oy));
                var bentAngle = (float)Math.Atan2(player.Y - target.Y, player.X - target.X);
                trick.Bent = CrystalBeam(context, enemy, beamRow, enraged, boss, target.X, target.Y, bentAngle, warn, duration);
            }
            BossShots.Hold(enemy, total);
            return total;
        }

        private static DivisionBossBeam CrystalBeam(CombatContext context, Enemy enemy, LegionBossBeamData row, bool enraged,
            LegionBossData boss, float x, float y, float angle, float warn, float duration)
        {
            var beam = DivisionBossBeams.Cast(context, enemy);
            beam.HasAbsoluteOrigin = true;
            beam.OriginX = x;
            beam.OriginY = y;
            beam.AngleMode = DivisionBossBeamAngleType.Fixed;
            beam.Angle = angle;
            beam.Warn = warn;
            beam.Duration = duration;
            beam.Width = row.BeamWidth;
            BossBeams.Tint(beam, boss.PrimaryColor, boss.SecondColor);
            return beam;
        }

        private static bool TickCrystal(CombatContext context, Enemy enemy, LegionBossTrick trick)
        {
            var row = trick.Row;
            for(int i = 0; i < trick.ShotList.Count; ++i)
            {
                var shot = trick.ShotList[i];
                if (shot.Removed == false || shot.HitsLeft > 0 || shot.ArtPath == row.BrokenArtPath
                    || string.IsNullOrEmpty(row.BrokenArtPath))
                {
                    continue;
                }
                var broken = BossShots.Shot(context, enemy, shot.X, shot.Y, BossShots.Down, 0f, shot.R,
                    trick.Total - trick.Age + 1f, row.SpriteType);
                if (broken == null)
                {
                    continue;
                }
                broken.DamageScale = 0f;
                broken.ArtPath = row.BrokenArtPath;
                broken.ArtRgb = shot.ArtRgb;
                trick.ShotList[i] = broken;
            }
            if (trick.Target != null && trick.Target.Removed && trick.Bent != null)
            {
                trick.Beam.Length = 0f;
                trick.Bent.Warn = 0f;
                trick.Bent.Duration = 0f;
                trick.Bent = null;
            }
            return trick.Age > trick.Total;
        }

        public static float BlackEmbers(CombatContext context, Enemy enemy, LegionBossState state, LegionBossPatternData row,
            bool enraged, DivisionBossMuzzleType muzzle)
        {
            var total = row.TelegraphSeconds + BossShots.Duration(row, enraged);
            var trick = Add(state, LegionBossTrickType.Embers, row, muzzle, enraged, total);
            var count = BossShots.Count(row, enraged);
            var half = CombatContext.VisibleWidth * 0.5f - row.BlastRadius;
            var lowerTop = context.Field.CamY;
            var lowerSpan = CombatContext.VisibleHeight * 0.5f - row.BlastRadius;
            for(int n = 0; n < count; ++n)
            {
                var x = context.Field.CamX + ((float)RandomUtil.Value * 2f - 1f) * half;
                var y = lowerTop + row.BlastRadius + (float)RandomUtil.Value * lowerSpan;
                var shot = BossShots.Shot(context, enemy, x, y, BossShots.Down, 0f, row.Radius, total + 1f, row.SpriteType);
                if (shot == null)
                {
                    break;
                }
                shot.HitsLeft = row.HitsToBreak;
                shot.DamageScale = 0f;
                shot.ArtPath = row.ArtPath;
                shot.ArtRgb = ColorHelper.ToRgb(ColorType.RedDark);
                var ember = new LegionBossEmber { Shot = shot, SpreadT = row.TelegraphSeconds + row.EmberSpreadSeconds };
                AddFire(context, row, ember, x, y, row.TelegraphSeconds);
                trick.EmberList.Add(ember);
            }
            BossShots.Hold(enemy, row.TelegraphSeconds);
            return total;
        }

        private static void AddFire(CombatContext context, LegionBossPatternData row, LegionBossEmber ember, float x, float y,
            float warn)
        {
            ember.FireXList.Add(x);
            ember.FireYList.Add(y);
            ember.LitList.Add(warn);
            DivisionBossTelegraphs.Zone(context, x, y, row.BlastRadius, warn);
            var fire = CombatFx.AddFlipbook(context, row.FireArtPath, x, y, row.BlastRadius * 2f,
                row.FlipbookFramesPerSecond, true, warn, ColorType.RedDark, row.FireAlpha, true);
            if (fire != null)
            {
                ember.FireFxList.Add(fire);
            }
        }

        private static float FireArea(LegionBossTrick trick)
        {
            var count = 0;
            for(int i = 0; i < trick.EmberList.Count; ++i)
            {
                count += trick.EmberList[i].FireXList.Count;
            }
            return count * (float)Math.PI * trick.Row.BlastRadius * trick.Row.BlastRadius;
        }

        private static bool TickEmbers(CombatContext context, DamageSystem damage, LegionBossTrick trick, float dt)
        {
            var row = trick.Row;
            var limit = CombatContext.VisibleWidth * CombatContext.VisibleHeight * 0.5f * row.EmberAreaMaxFraction;
            var player = context.PlayerState;
            var half = CombatContext.VisibleWidth * 0.5f - row.BlastRadius;
            for(int i = trick.EmberList.Count - 1; i >= 0; --i)
            {
                var ember = trick.EmberList[i];
                if (ember.Shot.Removed)
                {
                    Douse(ember);
                    trick.EmberList.RemoveAt(i);
                    continue;
                }
                if (trick.Age >= ember.SpreadT && ember.FireXList.Count < row.EmberSpreadCount
                    && FireArea(trick) + (float)Math.PI * row.BlastRadius * row.BlastRadius <= limit)
                {
                    ember.SpreadT += row.EmberSpreadSeconds;
                    var last = ember.FireXList.Count - 1;
                    var angle = (float)(RandomUtil.Value * BossShots.Tau);
                    var x = Math.Max(context.Field.CamX - half, Math.Min(context.Field.CamX + half,
                        ember.FireXList[last] + (float)Math.Cos(angle) * row.BlastRadius * 1.2f));
                    var y = Math.Max(context.Field.CamY + row.BlastRadius, Math.Min(context.Field.CamY
                        + CombatContext.VisibleHeight * 0.5f - row.BlastRadius,
                        ember.FireYList[last] + (float)Math.Sin(angle) * row.BlastRadius * 1.2f));
                    AddFire(context, row, ember, x, y, row.TelegraphSeconds);
                }
                for(int f = 0; f < ember.FireXList.Count; ++f)
                {
                    ember.LitList[f] -= dt;
                    if (ember.LitList[f] > 0f)
                    {
                        continue;
                    }
                    DivisionBossTelegraphs.Zone(context, ember.FireXList[f], ember.FireYList[f], row.BlastRadius, dt * 2f);
                    if (context.Over == false && damage.ElpisHittable()
                        && CombatCollision.TouchesElpis(context, ember.FireXList[f], ember.FireYList[f], row.BlastRadius))
                    {
                        damage.BurnPlayer(dt, false);
                    }
                }
            }
            return trick.Age > trick.Total;
        }
    }
}
