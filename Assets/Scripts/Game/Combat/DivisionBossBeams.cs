using System;
using System.Collections.Generic;

namespace Game.Combat
{
    public static class DivisionBossBeams
    {
        public const float CastMargin = -60f;

        public const float DeathCutPad = 0.15f;

        public static DivisionBossBeam Cast(CombatContext context, Enemy source)
        {
            var beam = context.Pools.DivisionBossBeams.Get();
            beam.Source = source;
            beam.WallCamX = context.Field.CamX;
            beam.T = 0f;
            context.DivisionBossBeamList.Add(beam);
            return beam;
        }

        public static int Steps(DivisionBossBeam beam)
        {
            if (beam.T < beam.Warn || beam.StepSeconds <= 0f)
            {
                return 0;
            }
            return (int)((beam.T - beam.Warn) / beam.StepSeconds);
        }

        public static float StepAngleAt(DivisionBossBeam beam, int steps)
        {
            var offset = (double)beam.StepAngle * steps;
            var limit = (double)beam.StepLimit;
            if (limit <= 0d)
            {
                return (float)(beam.Angle + offset);
            }
            var period = limit * 4d;
            var u = (offset + limit) % period;
            if (u < 0d)
            {
                u += period;
            }
            var folded = u < limit * 2d ? u - limit : limit * 3d - u;
            return (float)(beam.Angle + folded);
        }

        public static float AngleOf(DivisionBossBeam beam)
        {
            switch (beam.AngleMode)
            {
                case DivisionBossBeamAngleType.Sweep:
                {
                    var k = beam.T < beam.Warn
                        ? 0f
                        : Math.Min(1f, (beam.T - beam.Warn) / Math.Max(0.01f, beam.Duration));
                    return beam.SweepFrom + (beam.SweepTo - beam.SweepFrom) * k;
                }
                case DivisionBossBeamAngleType.Step:
                    return StepAngleAt(beam, Steps(beam));
                default:
                    return beam.Angle;
            }
        }

        public static void Origin(DivisionBossBeam beam, out float x, out float y)
        {
            if (beam.HasAbsoluteOrigin)
            {
                x = beam.OriginX;
                y = beam.OriginY;
                return;
            }
            if (beam.Source.LegionBoss != null)
            {
                LegionBossMuzzles.ToWorld(beam.Source, beam.LocalX, beam.LocalY, out x, out y);
                return;
            }
            DivisionBossMuzzles.ToWorld(beam.Source, beam.LocalX, beam.LocalY, out x, out y);
        }

        public static void Geometry(CombatContext context, DivisionBossBeam beam, float angle,
            out float x0, out float y0, out float x1, out float y1)
        {
            Origin(beam, out x0, out y0);
            Wall(context, beam.WallCamX, x0, y0, angle, CastMargin, out x1, out y1);
            var length = beam.ToBottom
                ? context.Field.CamY + CombatContext.VisibleHeight * 0.5f - CastMargin - y0
                : beam.Length;
            if (beam.Mirrored)
            {
                Wall(context, beam.WallCamX, x0, y0, (float)Math.PI - angle, CastMargin, out var mx, out var my);
                var mirror = (float)Math.Sqrt((mx - x0) * (mx - x0) + (my - y0) * (my - y0));
                if (length <= 0f || mirror < length)
                {
                    length = mirror;
                }
            }
            if (length <= 0f)
            {
                return;
            }
            var dx = x1 - x0;
            var dy = y1 - y0;
            if (dx * dx + dy * dy > length * length)
            {
                x1 = x0 + (float)Math.Cos(angle) * length;
                y1 = y0 + (float)Math.Sin(angle) * length;
            }
        }

        public static void Wall(CombatContext context, float x, float y, float angle, float margin,
            out float hitX, out float hitY)
        {
            Wall(context, context.Field.CamX, x, y, angle, margin, out hitX, out hitY);
        }

        private static void Wall(CombatContext context, float camX, float x, float y, float angle, float margin,
            out float hitX, out float hitY)
        {
            var field = context.Field;
            var x0 = camX - CombatContext.VisibleWidth * 0.5f + margin;
            var x1 = camX + CombatContext.VisibleWidth * 0.5f - margin;
            var y0 = field.CamY - CombatContext.VisibleHeight * 0.5f + margin;
            var y1 = field.CamY + CombatContext.VisibleHeight * 0.5f - margin;

            var dx = (float)Math.Cos(angle);
            var dy = (float)Math.Sin(angle);
            var tx = 1e9f;
            var ty = 1e9f;
            if (dx > 1e-6f)
            {
                tx = (x1 - x) / dx;
            }
            else if (dx < -1e-6f)
            {
                tx = (x0 - x) / dx;
            }
            if (dy > 1e-6f)
            {
                ty = (y1 - y) / dy;
            }
            else if (dy < -1e-6f)
            {
                ty = (y0 - y) / dy;
            }

            var t = tx < ty ? tx : ty;
            if (t < 0.001f)
            {
                t = 0.001f;
            }
            hitX = x + dx * t;
            hitY = y + dy * t;
        }

        public static bool Live(CombatContext context, DivisionBossBeam beam)
        {
            return beam.T >= beam.Warn && beam.T < beam.Warn + beam.Duration && context.Over == false;
        }

        public static bool Casting(CombatContext context, Enemy source)
        {
            var list = context.DivisionBossBeamList;
            for(int i = 0; i < list.Count; ++i)
            {
                if (list[i].Source == source)
                {
                    return true;
                }
            }
            return false;
        }

        public static void Tick(CombatContext context, DamageSystem damage, float dt)
        {
            var list = context.DivisionBossBeamList;
            for(int i = list.Count - 1; i >= 0; --i)
            {
                var beam = list[i];
                var source = beam.Source;
                beam.T += dt * SkillStatus.AttackSpeedScale(source);

                if (source != null && (source.Dead || source.Hp <= 0f))
                {
                    if (beam.T < beam.Warn)
                    {
                        Release(context, list, i);
                        continue;
                    }
                    var cut = beam.T - beam.Warn + DeathCutPad;
                    if (cut < beam.Duration)
                    {
                        beam.Duration = cut;
                    }
                }

                var live = Live(context, beam);
                if (live)
                {
                    beam.OriginX += beam.DriftX * dt;
                    Geometry(context, beam, AngleOf(beam), out var x0, out var y0, out var x1, out var y1);
                    if (CombatCollision.ElpisInSegment(context, x0, y0, x1, y1, beam.Width))
                    {
                        var scale = beam.HitMultiplier > 0d ? (float)beam.HitMultiplier : 1f;
                        damage.BurnPlayer(dt * scale * SkillStatus.AttackScale(source), false);
                    }
                }

                if (beam.T >= beam.Warn + beam.Duration)
                {
                    Release(context, list, i);
                }
            }
        }

        public static void Clear(CombatContext context)
        {
            var list = context.DivisionBossBeamList;
            for(int i = list.Count - 1; i >= 0; --i)
            {
                Release(context, list, i);
            }
        }

        private static void Release(CombatContext context, List<DivisionBossBeam> list, int index)
        {
            var beam = list[index];
            list.RemoveAt(index);
            beam.Removed = true;
            context.Pools.DivisionBossBeams.Release(beam);
        }
    }

    public static class DivisionBossTelegraphs
    {
        public static DivisionBossTelegraph Add(CombatContext context, float x0, float y0, float x1, float y1,
            float width, float seconds)
        {
            var item = New(context, DivisionBossTelegraphType.Line, seconds);
            item.X0 = x0;
            item.Y0 = y0;
            item.X1 = x1;
            item.Y1 = y1;
            item.Width = width;
            return item;
        }

        public static void Ray(CombatContext context, float x, float y, float angle, float length,
            float width, float seconds)
        {
            Add(context, x, y, x + (float)Math.Cos(angle) * length, y + (float)Math.Sin(angle) * length,
                width, seconds);
        }

        public static void Zone(CombatContext context, float x, float y, float radius, float seconds)
        {
            var item = New(context, DivisionBossTelegraphType.Zone, seconds);
            item.X0 = item.X1 = x;
            item.Y0 = item.Y1 = y;
            item.Radius = radius;
        }

        private static DivisionBossTelegraph New(CombatContext context, DivisionBossTelegraphType kind, float seconds)
        {
            var item = context.Pools.DivisionBossTelegraphs.Get();
            item.Kind = kind;
            item.T = seconds;
            item.Total = seconds;
            context.DivisionBossTelegraphList.Add(item);
            return item;
        }

        public static void Tick(CombatContext context, float dt)
        {
            var list = context.DivisionBossTelegraphList;
            for(int i = list.Count - 1; i >= 0; --i)
            {
                var item = list[i];
                item.T -= dt;
                if (item.T > 0f)
                {
                    continue;
                }
                list.RemoveAt(i);
                context.Pools.DivisionBossTelegraphs.Release(item);
            }
        }

        public static void Clear(CombatContext context)
        {
            var list = context.DivisionBossTelegraphList;
            for(int i = list.Count - 1; i >= 0; --i)
            {
                context.Pools.DivisionBossTelegraphs.Release(list[i]);
                list.RemoveAt(i);
            }
        }
    }
}
