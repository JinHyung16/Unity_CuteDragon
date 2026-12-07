using System;
using Game.Core;
using Game.System;
using Game.Utility;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Combat
{
    public class WeaponMethodBeamHold : IWeaponMethod, IWeaponMethodRenderSource
    {
        private static readonly Color DefaultColor =
            new Color(56 / 255f, 214 / 255f, 255 / 255f);

        private Dictionary<string, Preset> _keyParamDict = new Dictionary<string, Preset>(4);
        private Dictionary<string, Live> _keyActiveDict = new Dictionary<string, Live>(4);
        private List<string> _keyList = new List<string>(4);
        private List<CombatSpinePoint> _renderList = new List<CombatSpinePoint>(64);

        private List<HoldBeam> _beamList = new List<HoldBeam>(2);

        private HashSet<int> _struckSet = new HashSet<int>();

        private HashSet<int> _heldSet = new HashSet<int>();

        private List<Enemy> _hitList = new List<Enemy>(16);

        private const int SmoothReach = 3;

        private const float HoldInset = 60f;

        private const float SubBarrelScale = 0.3f;


        void IWeaponMethod.Setup(CombatContext context)
        {
            _keyParamDict.Clear();
            _keyActiveDict.Clear();
            _keyList.Clear();
            _beamList.Clear();
        }

        void IWeaponMethod.Fire(CombatContext context, DamageSystem damage, WeaponFireRequest req)
        {
            var path = req.MethodPath ?? string.Empty;
            var preset = Params(path);
            if (req.Skill != null)
            {
                var v = req.Skill.Branch;
                var split = req.Via != null;
                var count = split ? Math.Max(1, req.Count) : Math.Max(1, (int)v.Get(AugmentValueType.Count));
                var fork = split && req.Target != null && SkillCombos.Is(req.Via);
                var remain = split && fork == false ? Remaining(req.Skill) : req.Duration;
                if (remain <= 0f)
                {
                    return;
                }
                var shot = SkillTriggers.Begin(req);
                for(int k = 0; k < count; ++k)
                {
                    _beamList.Add(new HoldBeam
                    {
                        Shot = shot,
                        Anchored = split && fork == false,
                        Fork = fork,
                        Held = fork ? req.Target : null,
                        HeldId = fork ? req.Target.Id : 0,
                        Angle = req.Angle,
                        Aim = req.Angle,
                        Follow = fork ? null : req.Skill.Module(SkillTriggerType.Fire, SkillModuleType.Follow),
                        Remain = remain,
                        Dmg = req.Dmg,
                        Tick = req.Tick,
                        Width = preset.Width * (req.SizeScale > 0f ? req.SizeScale : 1f),
                        Length = req.Range > 0f ? req.Range : SkillTargets.Diagonal() + preset.ExtraLength,
                        Color = WeaponVisualResolver.LineColor(req.VisualPath, ColorHelper.Get(req.Skill.ColorType)),
                        Strip = WeaponVisualResolver.StripOf(req.VisualPath, out var stripScale),
                        StripScale = stripScale,
                        VisualPath = req.VisualPath,
                        HitEffect = preset.HitEffect,
                        HitScale = preset.HitScale,
                        X = req.X,
                        Y = req.Y,
                        Side = split ? 0f : (k - (count - 1) * 0.5f) * preset.BarrelGap,
                        Duration = remain,
                        IntroSeconds = preset.IntroSeconds,
                        OutroSeconds = preset.OutroSeconds,
                        Charge = v.Get(AugmentValueType.GrowthRatio),
                        Sweep = v.Get(AugmentValueType.SweepArc),
                    });
                }
                return;
            }

            var key = path + "|" + req.Source;
            Live live;
            if (_keyActiveDict.TryGetValue(key, out live) == false)
            {
                live = new Live();
                live.BarrelArray = NewBarrels(preset);
                live.Path = path;
            }
            live.Remain = req.Duration > 0f ? req.Duration : preset.Duration;
            live.Dps = req.Dmg;
            live.Targets = req.Targets;
            live.FollowSeconds = req.FollowSeconds;
            live.Source = req.Source;
            live.Width = (req.Width > 0f ? req.Width : preset.Width) * (req.SizeScale > 0f ? req.SizeScale : 1f);
            live.Color = WeaponVisualResolver.LineColor(req.VisualPath, DefaultColor);
            live.Strip = WeaponVisualResolver.StripOf(req.VisualPath, out _);
            live.OffsetScale = req.Sub ? SubBarrelScale : 1f;
            _keyActiveDict[key] = live;
        }

        void IWeaponMethod.Tick(CombatContext context, DamageSystem damage, float dt)
        {
            TickSkill(context, damage, dt);
            if (_keyActiveDict.Count == 0 || dt <= 0f)
            {
                return;
            }

            _keyList.Clear();
            foreach (var kv in _keyActiveDict)
            {
                _keyList.Add(kv.Key);
            }

            var pl = context.PlayerState;
            for(int j = 0; j < _keyList.Count; ++j)
            {
                var key = _keyList[j];
                var live = _keyActiveDict[key];
                var p = Params(live.Path);
                var originX = pl.X;
                var originY = pl.Y;
                CombatSquad.ShotOrigin(context, live.Source, ref originX, ref originY);
                originY -= CombatMuzzle.Forward(context, CombatSquad.IdOf(context, live.Source));

                live.Remain -= dt;
                live.SweepT += dt;
                var expired = live.Remain <= 0f;

                if (context.Over == false)
                {
                    var len = SkillTargets.Diagonal() + p.ExtraLength;
                    var r = (byte)(live.Color.r * 255f);
                    var g = (byte)(live.Color.g * 255f);
                    var b = (byte)(live.Color.b * 255f);
                    var aim = WeaponCalculator.SweepAngle(pl.Angle, live.SweepT, p.SweepArc, p.SweepSpeed);
                    var nx = (float)Math.Cos(aim + Math.PI / 2.0);
                    var ny = (float)Math.Sin(aim + Math.PI / 2.0);

                    var slots = live.BarrelArray.Length;
                    for(int i = 0; i < slots; ++i)
                    {
                        var pair = i < slots / 2 ? slots / 2 - 1 - i : i - slots / 2;
                        var side = i < slots / 2 ? -1 : 1;
                        var off = slots > 1
                            ? WeaponCalculator.BarrelOffset(p.BarrelGap, p.BarrelStep, pair, side)
                            : 0f;
                        var angle = WeaponCalculator.FanAngle(aim, i, slots, p.Spread);
                        off *= live.OffsetScale;
                        var mx = originX + nx * off;
                        var my = originY + ny * off;

                        Advance(ref live.BarrelArray[i], p, live.FollowSeconds > 0f ? len / live.FollowSeconds : p.SpineSpeed, mx, my, angle, len, dt);
                        Build(live.BarrelArray[i], mx, my, angle, len);
                        Burn(context, damage, p, live, mx, my, dt);
                        CombatFx.AddBeamSpine(context, _renderList, _renderList.Count, live.Width,
                            p.EffectLife, r, g, b, BeamVariantType.HoldBeam, spritePath: live.Strip);
                    }
                }

                if (expired)
                {
                    _keyActiveDict.Remove(key);
                }
                else
                {
                    _keyActiveDict[key] = live;
                }
            }
        }

        private void TickSkill(CombatContext context, DamageSystem damage, float dt)
        {
            var pl = context.PlayerState;
            for(int i = _beamList.Count - 1; i >= 0; --i)
            {
                var beam = _beamList[i];
                var shot = beam.Shot;
                beam.Remain -= dt;
                if (beam.Remain <= 0f || context.Over)
                {
                    _beamList.RemoveAt(i);
                    continue;
                }
                var fromX = pl.X;
                var fromY = pl.Y;
                if (beam.Anchored)
                {
                    fromX = beam.X;
                    fromY = beam.Y;
                }
                else
                {
                    CombatSquad.Origin(context, shot.Skill.Card, ref fromX, ref fromY);
                    fromY -= CombatMuzzle.Forward(context, ExclusiveWeapons.ElpisOf(shot.Skill.Card));
                }
                if (beam.Follow != null)
                {
                    Hold(context, beam, fromX, fromY);
                    if (beam.Held != null)
                    {
                        var want = (float)Math.Atan2(beam.Held.Y - fromY, beam.Held.X - fromX);
                        beam.Aim = WeaponCalculator.TurnToward(beam.Aim, want,
                            beam.Follow.Values.Get(AugmentValueType.TurnSpeed) * dt);
                    }
                    else
                    {
                        beam.RayList.Clear();
                        beam.BendLength = 0f;
                        beam.BendNext = null;
                        continue;
                    }
                }
                else if (beam.Fork)
                {
                    if (beam.Held.Id != beam.HeldId || SkillTargets.Pickable(context, beam.Held) == false)
                    {
                        _beamList.RemoveAt(i);
                        continue;
                    }
                    beam.Aim = (float)Math.Atan2(beam.Held.Y - fromY, beam.Held.X - fromX);
                }
                var progress = beam.Duration > 0f ? Math.Min(1f, (beam.Duration - beam.Remain) / beam.Duration) : 0f;
                beam.Angle = beam.Aim + beam.Sweep * (progress - 0.5f);
                if (shot.GrowT > 0f)
                {
                    shot.GrowT -= dt;
                }
                var width = beam.Width * shot.Size * (1f + beam.Charge * progress);
                var sideX = (float)Math.Cos(beam.Angle + WeaponCalculator.Pi * 0.5f) * beam.Side;
                var sideY = (float)Math.Sin(beam.Angle + WeaponCalculator.Pi * 0.5f) * beam.Side;
                beam.X = fromX + (beam.Anchored ? 0f : sideX);
                beam.Y = fromY + (beam.Anchored ? 0f : sideY);
                beam.Drawn = width;
                beam.Reach = Math.Min(beam.Length, SkillTargets.EdgeReach(context, beam.X, beam.Y, beam.Angle));
                if (beam.Held != null)
                {
                    var hx = beam.Held.X - beam.X;
                    var hy = beam.Held.Y - beam.Y;
                    beam.Reach = Math.Min(beam.Reach, (float)Math.Sqrt(hx * hx + hy * hy));
                }
                if (SkillEffects.Has(beam.VisualPath) == false)
                {
                    CombatFx.AddBeamRay(context, beam.X, beam.Y, beam.Angle, beam.Reach, width * beam.StripScale * Envelope(beam),
                    dt * 1.5f, (byte)(beam.Color.r * 255f), (byte)(beam.Color.g * 255f), (byte)(beam.Color.b * 255f),
                    BeamVariantType.PierceBeam, shot.GrowT > 0f, false, beam.Strip);
                }
                var bend = shot.Main ? shot.Skill.Module(SkillTriggerType.Hit, SkillModuleType.AngleBonus) : null;
                RefreshBend(context, beam, bend);
                if (beam.RayList.Count > 0 && SkillEffects.Has(beam.VisualPath) == false)
                {
                    DrawBend(context, beam, width * beam.StripScale * Envelope(beam), dt);
                }
                beam.TickT -= dt;
                if (beam.TickT > 0f)
                {
                    continue;
                }
                beam.TickT += beam.Tick;
                var dx = (float)Math.Cos(beam.Angle);
                var dy = (float)Math.Sin(beam.Angle);
                var hits = 0;
                Enemy first = null;
                var firstDepth = float.MaxValue;
                _struckSet.Clear();
                var enemies = context.EnemyList;
                for(int j = enemies.Count - 1; j >= 0; --j)
                {
                    if (j >= enemies.Count)
                    {
                        continue;
                    }
                    var e = enemies[j];
                    if (SkillTargets.Pickable(context, e) == false || (beam.Held != null && shot.Pierce == 0 && e != beam.Held)
                        || CombatCollision.Band(beam.X, beam.Y, dx, dy, beam.Reach, width, e.X, e.Y, e.R) == false)
                    {
                        continue;
                    }
                    hits++;
                    _struckSet.Add(e.Id);
                    var depth = (e.X - beam.X) * dx + (e.Y - beam.Y) * dy;
                    if (depth < firstDepth)
                    {
                        first = e;
                        firstDepth = depth;
                    }
                    SkillTriggers.Hit(context, damage, shot, e, beam.Dmg, beam.Angle, true);
                    CombatHit.Flash(context, e, beam.Angle, beam.Tick * 0.9f);
                    if (string.IsNullOrEmpty(beam.HitEffect) == false)
                    {
                        SkillEffects.Pop(context, shot, beam, beam.HitEffect, e.X, e.Y,
                            Math.Min(e.R, GameRoot.Instance.EnemyStatDataContainer.Get(EnemyType.Tank).Radius) * beam.HitScale, beam.Angle);
                    }
                }
                SkillTriggers.Settle(shot, hits);
                beam.BendLength = 0f;
                beam.BendNext = null;
                if (bend != null && first != null)
                {
                    beam.BendFirst = first;
                    beam.BendX = beam.X + dx * firstDepth;
                    beam.BendY = beam.Y + dy * firstDepth;
                    beam.BendLength = beam.Reach - firstDepth;
                    Refract(context, damage, beam, bend, width);
                }
            }
        }

        private void Refract(CombatContext context, DamageSystem damage, HoldBeam beam, CombatSkillModule bend, float width)
        {
            var v = bend.Values;
            var n = (int)v.Get(AugmentValueType.Count);
            var bonus = v.Get(AugmentValueType.ArcBonus);
            var scale = v.Or(AugmentValueType.Amount, 1f);
            var enemies = context.EnemyList;
            if (n == 1)
            {
                var next = SkillTargets.Nearest(context, beam.BendX, beam.BendY, float.MaxValue, _struckSet);
                beam.BendLength = 0f;
                if (next == null)
                {
                    return;
                }
                var turn = (float)Math.Atan2(next.Y - beam.BendY, next.X - beam.BendX);
                beam.BendAngle = turn;
                beam.BendLength = WeaponCalculator.Length(next.X - beam.BendX, next.Y - beam.BendY);
                beam.BendNext = next;
                _struckSet.Add(next.Id);
                SkillTriggers.Hit(context, damage, beam.Shot, next,
                    beam.Dmg * scale * SkillTriggers.ArcScale(bonus, WeaponCalculator.AngleDelta(turn, beam.Angle)), turn, true);
                return;
            }
            for(int k = 0; k < n; ++k)
            {
                var offset = WeaponCalculator.FanAngle(0f, k, n, v.Get(AugmentValueType.Arc));
                var a = beam.Angle + offset;
                var dx = (float)Math.Cos(a);
                var dy = (float)Math.Sin(a);
                for(int j = enemies.Count - 1; j >= 0; --j)
                {
                    if (j >= enemies.Count)
                    {
                        continue;
                    }
                    var e = enemies[j];
                    if (CombatCollision.Hittable(e) == false || _struckSet.Contains(e.Id)
                        || CombatCollision.Band(beam.BendX, beam.BendY, dx, dy,
                            Math.Min(beam.BendLength, SkillTargets.EdgeReach(context, beam.BendX, beam.BendY, a)), width, e.X, e.Y, e.R) == false)
                    {
                        continue;
                    }
                    _struckSet.Add(e.Id);
                    SkillTriggers.Hit(context, damage, beam.Shot, e, beam.Dmg * scale * SkillTriggers.ArcScale(bonus, offset), a, true);
                }
            }
        }

        private static void RefreshBend(CombatContext context, HoldBeam beam, CombatSkillModule bend)
        {
            beam.RayList.Clear();
            if (bend == null || beam.BendLength <= 0f)
            {
                return;
            }
            var v = bend.Values;
            var n = (int)v.Get(AugmentValueType.Count);
            if (n == 1 && beam.BendNext != null && beam.BendNext.Dead == false)
            {
                if (beam.BendFirst != null && beam.BendFirst.Dead == false)
                {
                    var depth = (beam.BendFirst.X - beam.X) * (float)Math.Cos(beam.Angle)
                        + (beam.BendFirst.Y - beam.Y) * (float)Math.Sin(beam.Angle);
                    beam.BendX = beam.X + (float)Math.Cos(beam.Angle) * depth;
                    beam.BendY = beam.Y + (float)Math.Sin(beam.Angle) * depth;
                }
                beam.BendAngle = (float)Math.Atan2(beam.BendNext.Y - beam.BendY, beam.BendNext.X - beam.BendX);
                beam.BendLength = WeaponCalculator.Length(beam.BendNext.X - beam.BendX, beam.BendNext.Y - beam.BendY);
            }
            for(int k = 0; k < n; ++k)
            {
                var a = n == 1 ? beam.BendAngle : beam.Angle + WeaponCalculator.FanAngle(0f, k, n, v.Get(AugmentValueType.Arc));
                var length = n == 1 ? beam.BendLength : Math.Min(beam.BendLength, SkillTargets.EdgeReach(context, beam.BendX, beam.BendY, a));
                beam.RayList.Add(new Vector2(a, length));
            }
        }

        private static void DrawBend(CombatContext context, HoldBeam beam, float width, float dt)
        {
            for(int k = 0; k < beam.RayList.Count; ++k)
            {
                CombatFx.AddBeamRay(context, beam.BendX, beam.BendY, beam.RayList[k].x, beam.RayList[k].y, width, dt * 1.5f,
                    (byte)(beam.Color.r * 255f), (byte)(beam.Color.g * 255f), (byte)(beam.Color.b * 255f),
                    BeamVariantType.PierceBeam, beam.Shot.GrowT > 0f, false, beam.Strip);
            }
        }

        private static float Envelope(HoldBeam beam)
        {
            var grow = beam.IntroSeconds > 0f ? Math.Min(1f, (beam.Duration - beam.Remain) / beam.IntroSeconds) : 1f;
            if (beam.OutroSeconds > 0f)
            {
                grow = Math.Min(grow, beam.Remain / beam.OutroSeconds);
            }
            return Math.Max(0f, grow);
        }

        private Barrel[] NewBarrels(Preset p)
        {
            var slots = p.BarrelPairs > 0 ? p.BarrelPairs * 2 : 1;
            var barrels = new Barrel[slots];
            for(int i = 0; i < slots; ++i)
            {
                barrels[i].NodeList = new List<SpineNode>(64);
            }
            return barrels;
        }

        private void Advance(ref Barrel barrel, Preset p, float speed, float mx, float my, float angle,
            float len, float dt)
        {
            var nodes = barrel.NodeList;
            if (speed <= 0f || p.SpineStep <= 0f)
            {
                nodes.Clear();
                return;
            }

            var step = speed * dt;
            var w = 0;
            for(int i = 0; i < nodes.Count; ++i)
            {
                var node = nodes[i];
                node.X += node.Ax * step;
                node.Y += node.Ay * step;
                node.Travel += step;
                if (node.Travel <= len)
                {
                    nodes[w++] = node;
                }
            }
            if (w < nodes.Count)
            {
                nodes.RemoveRange(w, nodes.Count - w);
            }

            var fromX = barrel.Started ? barrel.LastX : mx;
            var fromY = barrel.Started ? barrel.LastY : my;
            barrel.Emit += step;
            while (barrel.Emit >= p.SpineStep)
            {
                barrel.Emit -= p.SpineStep;
                var born = new SpineNode();
                born.Ax = (float)Math.Cos(angle);
                born.Ay = (float)Math.Sin(angle);
                born.Travel = barrel.Emit;
                var back = Math.Min(1f, born.Travel / step);
                born.X = mx + (fromX - mx) * back + born.Ax * born.Travel;
                born.Y = my + (fromY - my) * back + born.Ay * born.Travel;
                nodes.Insert(0, born);
            }
            barrel.LastX = mx;
            barrel.LastY = my;
            barrel.Started = true;
        }

        private void Build(Barrel barrel, float mx, float my, float angle, float len)
        {
            _renderList.Clear();
            var head = new CombatSpinePoint();
            head.X = mx;
            head.Y = my;
            _renderList.Add(head);

            var nodes = barrel.NodeList;
            for(int i = 0; i < nodes.Count; ++i)
            {
                var point = new CombatSpinePoint();
                var from = Math.Max(0, i - SmoothReach);
                var to = Math.Min(nodes.Count - 1, i + SmoothReach);
                for(int k = from; k <= to; ++k)
                {
                    point.X += nodes[k].X;
                    point.Y += nodes[k].Y;
                }
                point.X /= to - from + 1;
                point.Y /= to - from + 1;
                _renderList.Add(point);
            }

            if (_renderList.Count < 2)
            {
                var tip = new CombatSpinePoint();
                tip.X = mx + (float)Math.Cos(angle) * len;
                tip.Y = my + (float)Math.Sin(angle) * len;
                _renderList.Add(tip);
            }
        }

        private void Burn(CombatContext context, DamageSystem damage, Preset p, Live live, float originX, float originY, float dt)
        {
            _hitList.Clear();
            for(int i = context.EnemyList.Count - 1; i >= 0; --i)
            {
                var e = context.EnemyList[i];
                if (e.Dead == false && OnSpine(e, p, live.Width))
                {
                    _hitList.Add(e);
                }
            }
            if (live.Targets > 0 && _hitList.Count > live.Targets)
            {
                _hitList.Sort((a, b) => DistanceSq(a, originX, originY).CompareTo(DistanceSq(b, originX, originY)));
                _hitList.RemoveRange(live.Targets, _hitList.Count - live.Targets);
            }
            for(int i = 0; i < _hitList.Count; ++i)
            {
                if (_hitList[i].Dead == false)
                {
                    CombatHit.DealOverTime(context, damage, _hitList[i], live.Dps * dt, live.Source);
                }
            }
        }

        private static float DistanceSq(Enemy e, float x, float y)
        {
            var dx = e.X - x;
            var dy = e.Y - y;
            return dx * dx + dy * dy;
        }

        private bool OnSpine(Enemy e, Preset p, float width)
        {
            if (CombatCollision.Hittable(e) == false)
            {
                return false;
            }
            for(int i = 1; i < _renderList.Count; ++i)
            {
                var ax = _renderList[i - 1].X;
                var ay = _renderList[i - 1].Y;
                var bx = _renderList[i].X;
                var by = _renderList[i].Y;
                var dx = bx - ax;
                var dy = by - ay;
                var lenSq = dx * dx + dy * dy;
                if (lenSq <= 0.0001f)
                {
                    continue;
                }
                if (i == 1 && p.BackCut > 0f)
                {
                    var cut = p.BackCut / (float)Math.Sqrt(lenSq);
                    if (cut >= 1f)
                    {
                        continue;
                    }
                    ax += dx * cut;
                    ay += dy * cut;
                }
                if (CombatCollision.Segment(ax, ay, bx, by, width, e.X, e.Y, e.R))
                {
                    return true;
                }
            }
            return false;
        }

        private Preset Params(string methodPath)
        {
            var key = methodPath ?? string.Empty;
            if (_keyParamDict.TryGetValue(key, out var p))
            {
                return p;
            }

            var data = GameRoot.Instance.WeaponMethodBeamHoldDataContainer.Get(key);
            p.Width = data.Width;
            p.Duration = data.DurationSeconds;
            p.ExtraLength = data.ExtraLength;
            p.BackCut = data.BackCutLength;
            p.EffectLife = data.EffectLifeSeconds;
            p.IntroSeconds = data.IntroSeconds;
            p.OutroSeconds = data.OutroSeconds;
            p.SpineSpeed = data.SpineSpeed;
            p.SpineStep = data.SpineStep;
            p.BarrelPairs = data.BarrelPairs;
            p.BarrelGap = data.BarrelGap;
            p.BarrelStep = data.BarrelStep;
            p.Spread = data.Spread;
            p.SweepArc = data.SweepArc;
            p.SweepSpeed = data.SweepSpeed;
            p.HitEffect = data.HitEffectPath;
            p.HitScale = data.HitEffectScale;

            _keyParamDict[key] = p;
            return p;
        }

        private struct Preset
        {
            public float Width;
            public float Duration;
            public float ExtraLength;
            public float BackCut;
            public float EffectLife;
            public float HitScale;
            public string HitEffect;
            public float SpineSpeed;
            public float SpineStep;
            public int BarrelPairs;
            public float BarrelGap;
            public float BarrelStep;
            public float Spread;
            public float SweepArc;
            public float SweepSpeed;
            public float IntroSeconds;
            public float OutroSeconds;
        }

        private struct SpineNode
        {
            public float X;
            public float Y;
            public float Ax;
            public float Ay;
            public float Travel;
        }

        private struct Barrel
        {
            public List<SpineNode> NodeList;
            public float Emit;
            public float LastX;
            public float LastY;
            public bool Started;
        }

        void IWeaponMethodRenderSource.Collect(List<MethodRenderItem> output)
        {
            for(int i = 0; i < _beamList.Count; ++i)
            {
                var beam = _beamList[i];
                if (beam.Follow != null && beam.Held == null)
                {
                    continue;
                }
                SkillEffects.Track(output, beam, 0, beam.Shot, beam.VisualPath, beam.X, beam.Y, beam.Angle,
                    beam.Drawn * 0.5f * SkillTriggers.ScaleOf(beam.VisualPath), beam.Reach > 0f ? beam.Reach : beam.Length, Envelope(beam));
                for(int k = 0; k < beam.RayList.Count; ++k)
                {
                    SkillEffects.Track(output, beam, 1 + k, beam.Shot, beam.VisualPath, beam.BendX, beam.BendY, beam.RayList[k].x,
                        beam.Drawn * 0.5f * SkillTriggers.ScaleOf(beam.VisualPath), beam.RayList[k].y, Envelope(beam));
                }
            }
        }

        private float Remaining(CombatSkill skill)
        {
            var remain = 0f;
            for(int i = 0; i < _beamList.Count; ++i)
            {
                if (_beamList[i].Shot.Skill == skill && _beamList[i].Anchored == false && _beamList[i].Fork == false)
                {
                    remain = Math.Max(remain, _beamList[i].Remain);
                }
            }
            return remain;
        }

        public Enemy Held(CombatSkill skill)
        {
            for(int i = 0; i < _beamList.Count; ++i)
            {
                var beam = _beamList[i];
                if (beam.Shot.Skill == skill && beam.Follow != null && beam.Held != null && beam.Held.Dead == false
                    && beam.Held.Id == beam.HeldId)
                {
                    return beam.Held;
                }
            }
            return null;
        }

        private void Hold(CombatContext context, HoldBeam beam, float x, float y)
        {
            var held = beam.Held;
            var nearest = beam.Follow.Data.SkillTargetType == SkillTargetType.Nearest;
            var keep = held != null && held.Id == beam.HeldId && (nearest || held.Y < y) && SkillTargets.Pickable(context, held, HoldInset);
            _heldSet.Clear();
            for(int i = 0; i < _beamList.Count; ++i)
            {
                var other = _beamList[i];
                if (other != beam && other.Shot == beam.Shot && other.Held != null && other.Held.Dead == false)
                {
                    _heldSet.Add(other.Held.Id);
                }
            }
            if (keep && _heldSet.Contains(held.Id) == false)
            {
                return;
            }
            held = Catch(context, beam.Follow, x, y, _heldSet) ?? (keep ? held : Catch(context, beam.Follow, x, y, null));
            beam.Held = held;
            beam.HeldId = held != null ? held.Id : 0;
        }

        public static Enemy Catch(CombatContext context, CombatSkillModule follow, float x, float y, HashSet<int> exclude)
        {
            var held = follow.Data.SkillTargetType == SkillTargetType.Nearest
                ? SkillTargets.Nearest(context, x, y, float.MaxValue, exclude)
                : SkillTargets.NearestAbove(context, x, y, exclude);
            var range = follow.Values.Get(AugmentValueType.Range);
            if (held != null && (held.X - x) * (held.X - x) + (held.Y - y) * (held.Y - y) > range * range)
            {
                return null;
            }
            return held;
        }

        private class HoldBeam
        {
            public SkillShot Shot;
            public float Angle;
            public float Aim;
            public CombatSkillModule Follow;
            public bool Anchored;
            public bool Fork;
            public Enemy Held;
            public int HeldId;
            public float Remain;
            public float Dmg;
            public float Tick;
            public float TickT;
            public float Width;
            public float Length;
            public float Reach;
            public Color Color;
            public string Strip;
            public float StripScale;
            public string VisualPath;
            public string HitEffect;
            public float HitScale;
            public float X;
            public float Y;
            public float Side;
            public float Drawn;
            public float Charge;
            public float Sweep;
            public float Duration;
            public float IntroSeconds;
            public float OutroSeconds;
            public float BendX;
            public float BendY;
            public float BendLength;
            public float BendAngle;
            public Enemy BendFirst;
            public Enemy BendNext;
            public List<Vector2> RayList = new List<Vector2>(4);
        }

        private class Live
        {
            public float Remain;
            public float SweepT;
            public float Dps;
            public int Targets;
            public float FollowSeconds;
            public string Source;
            public string Path;
            public float OffsetScale = 1f;
            public float Width;
            public Color Color;
            public string Strip;
            public Barrel[] BarrelArray;
        }
    }
}
