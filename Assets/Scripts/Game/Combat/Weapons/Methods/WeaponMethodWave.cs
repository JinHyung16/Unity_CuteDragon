using System;
using Game.Core;
using System.Collections.Generic;

namespace Game.Combat
{
    public class WeaponMethodWave : IWeaponMethod, IWeaponMethodRenderSource
    {
        private const int PhaseWall = 1;

        private const int PhaseWallDone = 2;

        private string _source = Localization.GetString(LocalKey.WeaponMethod_Ripple);

        private Dictionary<string, Preset> _keyParamDict = new Dictionary<string, Preset>(4);

        private List<MethodField> _waveList = new List<MethodField>(16);

        private List<Vortex> _vorticeList = new List<Vortex>(2);

        void IWeaponMethod.Setup(CombatContext context)
        {
            _keyParamDict.Clear();
            _vorticeList.Clear();
            for(int i = 0; i < _waveList.Count; ++i)
            {
                context.Pools.Release(_waveList[i]);
            }
            _waveList.Clear();
        }

        void IWeaponMethod.Fire(CombatContext context, DamageSystem damage, WeaponFireRequest req)
        {
            if (context.Over)
            {
                return;
            }

            var p = Params(req.MethodPath);
            var n = req.Count > 0 ? req.Count : p.Count;
            var split = req.Skill != null ? req.Skill.Branch.Get(AugmentValueType.Arc) : 0f;
            var staggered = p.BandDelay > 0f && split <= 0f;
            var wall = req.Skill != null && req.Skill.BreakthroughSet.Contains(SkillBreakthroughType.TidalWaveWaterWall);

            for(int i = 0; i < n; ++i)
            {
                var a = req.Angle;
                var dmg = req.Dmg;
                if (n > 1 && split > 0f)
                {
                    a = WeaponCalculator.FanAngle(req.Angle, i, n, split);
                }
                else if (n > 1 && staggered == false)
                {
                    a = WeaponCalculator.StepAngle(req.Angle, i, n, p.SideAngle);
                    if (i != (n - 1) / 2)
                    {
                        dmg *= p.SideDamageFraction;
                    }
                }

                var w = context.Pools.MethodFields.Get();
                w.MethodPath = req.MethodPath;
                w.VisualPath = req.VisualPath;
                w.X = req.X;
                w.Y = req.Y;
                w.Angle = a;
                w.Speed = (req.Speed > 0f ? req.Speed : p.Speed) * SkillTriggers.SpeedOf(req);
                w.Width = WidthOf(req, p);
                w.EraseEnemyShot = req.EraseEnemyShot;
                w.Dmg = dmg;
                w.Traveled = 0f;
                w.Source = req.Source;
                w.Life = staggered ? p.BandDelay * i : 0f;
                w.Shot = SkillTriggers.Begin(req);
                w.HitSet = context.Pools.GetHitSet();
                if (wall)
                {
                    w.MaxDistance = req.Skill.Branch.Get(AugmentValueType.Distance);
                    w.Age = req.Skill.Branch.Get(AugmentValueType.HoldSeconds);
                }
                _waveList.Add(w);
            }
            _source = req.Source;
        }

        void IWeaponMethod.Tick(CombatContext context, DamageSystem damage, float dt)
        {
            for(int i = _waveList.Count - 1; i >= 0; --i)
            {
                var w = _waveList[i];
                var p = Params(w.MethodPath);
                if (w.Life > 0f)
                {
                    w.Life -= dt;
                    w.X = context.PlayerState.X;
                    w.Y = context.PlayerState.Y;
                    continue;
                }

                var held = Hold(w, dt);
                if (held == false)
                {
                    w.Speed += p.Acceleration * dt;
                }
                var step = held ? 0f : w.Speed * dt;
                var dx = (float)Math.Cos(w.Angle);
                var dy = (float)Math.Sin(w.Angle);

                w.Traveled += step;
                w.X += dx * step;
                w.Y += dy * step;

                var width = w.Width;
                if (context.Over == false)
                {
                    var backX = w.X - dx * p.BandBack;
                    var backY = w.Y - dy * p.BandBack;
                    var length = p.BandBack + p.BandFront;
                    for(int j = context.EnemyList.Count - 1; j >= 0; --j)
                    {
                        if (j >= context.EnemyList.Count)
                        {
                            continue;
                        }
                        var e = context.EnemyList[j];
                        if (CombatCollision.Hittable(e) == false || w.HitSet.Contains(e.Id)
                            || CombatCollision.Band(backX, backY, dx, dy, length, width, e.X, e.Y, e.R) == false)
                        {
                            continue;
                        }

                        w.HitSet.Add(e.Id);
                        if (w.Shot != null)
                        {
                            SkillTriggers.Hit(context, damage, w.Shot, e, w.Dmg, w.Angle);
                            continue;
                        }
                        var slowed = e.SlowT > 0f;
                        CombatHit.Strike(context, damage, e, w.Dmg, w.Source ?? _source);
                    }

                    if (w.Shot != null)
                    {
                        SkillTriggers.TouchBand(context, damage, w.Shot, backX, backY, dx, dy, length, width);
                    }
                    if (w.EraseEnemyShot || w.Phase == PhaseWall)
                    {
                        CombatCollision.EraseShotsInBand(context, backX, backY, dx, dy, length, width, false);
                    }
                }

                var rear = Math.Max(p.BandBack, p.DrawDepth - p.BandFront);
                if (FieldWorld.Leaving(context, w.X - dx * rear, w.Y - dy * rear, dx, dy, width * 0.5f))
                {
                    if (Edge(context, w, w.X - dx * rear, w.Y - dy * rear))
                    {
                        continue;
                    }
                    context.Pools.Release(w);
                    _waveList.RemoveAt(i);
                }
            }
            TickVortices(context, dt);
        }

        private static bool Hold(MethodField w, float dt)
        {
            if (w.MaxDistance <= 0f || w.Phase == PhaseWallDone)
            {
                return false;
            }
            if (w.Phase != PhaseWall)
            {
                if (w.Traveled < w.MaxDistance)
                {
                    return false;
                }
                w.Phase = PhaseWall;
            }
            w.Age -= dt;
            if (w.Age > 0f)
            {
                return true;
            }
            w.Phase = PhaseWallDone;
            return false;
        }

        private bool Edge(CombatContext context, MethodField w, float x, float y)
        {
            var shot = w.Shot;
            if (shot == null || shot.Main == false || context.Over || shot.TurnedBack)
            {
                return false;
            }
            var gather = shot.Skill.Module(SkillTriggerType.Edge, SkillModuleType.Gather);
            if (gather != null)
            {
                var radius = gather.Values.Get(AugmentValueType.Radius);
                var vortexY = Math.Max(y, FieldWorld.ViewY0(context) + radius);
                _vorticeList.Add(new Vortex
                {
                    X = x,
                    Y = vortexY,
                    Speed = w.Speed,
                    Remain = gather.Values.Get(AugmentValueType.Seconds),
                    Radius = radius,
                });
                SkillEffects.Ultimate(context, gather.Data.MomentVisualPath, gather.Owner.ColorType, x, vortexY, 0f,
                    radius, false, gather.Values.Get(AugmentValueType.Seconds));
            }
            if (shot.Skill.Module(SkillTriggerType.Edge, SkillModuleType.TurnBack) == null)
            {
                return false;
            }
            shot.TurnedBack = true;
            w.Angle += WeaponCalculator.Pi;
            w.HitSet.Clear();
            return true;
        }

        private void TickVortices(CombatContext context, float dt)
        {
            for(int i = _vorticeList.Count - 1; i >= 0; --i)
            {
                var vortex = _vorticeList[i];
                vortex.Remain -= dt;
                if (vortex.Remain <= 0f || context.Over)
                {
                    _vorticeList.RemoveAt(i);
                    continue;
                }
                SkillTriggers.Pull(context, vortex.Radius, vortex.X, vortex.Y, vortex.Speed, dt);
                _vorticeList[i] = vortex;
            }
        }

        void IWeaponMethodRenderSource.Collect(List<MethodRenderItem> output)
        {
            for(int i = 0; i < _waveList.Count; ++i)
            {
                var e = _waveList[i];
                if (e.Life > 0f)
                {
                    continue;
                }
                if (SkillEffects.Track(output, e, 0, e.Shot, e.VisualPath, e.X, e.Y, e.Angle, e.Width * 0.5f))
                {
                    continue;
                }
                var item = new MethodRenderItem();
                item.X = e.X;
                item.Y = e.Y;
                var p = Params(e.MethodPath);
                item.Angle = e.Angle;
                item.Radius = e.Width;
                item.VisualPath = e.VisualPath;
                if (p.DrawDepth > 0f)
                {
                    item.X = e.X - (float)Math.Cos(e.Angle) * (p.DrawDepth * 0.5f - p.BandFront);
                    item.Y = e.Y - (float)Math.Sin(e.Angle) * (p.DrawDepth * 0.5f - p.BandFront);
                    item.Width = e.Width;
                    item.Height = p.DrawDepth;
                }
                output.Add(item);
            }
        }

        private Preset Params(string methodPath)
        {
            var key = methodPath ?? string.Empty;
            if (_keyParamDict.TryGetValue(key, out var p))
            {
                return p;
            }
            
            var data = GameRoot.Instance.WeaponMethodWaveDataContainer.Get(key);
            p.Count = (int)data.Count;
            p.Speed = data.Speed;
            p.Width = data.Width;
            p.BandBack = data.BandBack;
            p.BandFront = data.BandFront;
            p.SideAngle = data.SideAngle;
            p.SideDamageFraction = data.SideDamageFraction;
            p.BandDelay = data.BandDelaySeconds;
            p.DrawDepth = data.DrawDepth;
            p.WidthShipScale = data.WidthElpisScale;
            p.MaxWidthShipScale = data.MaxWidthElpisScale;
            p.Acceleration = data.Acceleration;

            _keyParamDict[key] = p;
            return p;
        }

        private static float WidthOf(WeaponFireRequest req, Preset p)
        {
            var size = req.SizeScale > 0f ? req.SizeScale : 1f;
            if (req.Width > 0f || p.WidthShipScale <= 0f)
            {
                return (req.Width > 0f ? req.Width : p.Width) * size;
            }
            var body = GameRoot.Instance.ElpisConfigDataContainer.Data.ElpisBodyWidth;
            return Math.Min(body * p.WidthShipScale * size, body * p.MaxWidthShipScale);
        }

        private struct Preset
        {
            public int Count;
            public float Speed;
            public float Width;
            public float WidthShipScale;
            public float MaxWidthShipScale;
            public float Acceleration;
            public float BandBack;
            public float BandFront;
            public float SideAngle;
            public float SideDamageFraction;
            public float BandDelay;
            public float DrawDepth;
        }

        private struct Vortex
        {
            public float X;
            public float Y;
            public float Speed;
            public float Remain;
            public float Radius;
        }
    }
}
