using System;
using Game.Core;
using Game.DataLoader;
using System.Collections.Generic;

namespace Game.Combat
{
    public class WeaponMethodOrbit : IWeaponMethod, IWeaponMethodRenderSource
    {
        private Dictionary<string, Preset> _keyParamDict = new Dictionary<string, Preset>(4);

        private Dictionary<string, Live> _keyActiveDict = new Dictionary<string, Live>(4);

        private List<string> _keyList = new List<string>(4);

        private const long MaxPearls = 16;

        private const int PruneAt = 256;

        private List<SkillOrbit> _orbitList = new List<SkillOrbit>(2);

        private List<SkillOrbit> _satelliteList = new List<SkillOrbit>(8);

        private List<HomingBolt> _boltList = new List<HomingBolt>(8);


        void IWeaponMethod.Setup(CombatContext context)
        {
            _keyParamDict.Clear();
            _keyActiveDict.Clear();
            _orbitList.Clear();
            _satelliteList.Clear();
        }

        void IWeaponMethod.Fire(CombatContext context, DamageSystem damage, WeaponFireRequest req)
        {
            var p = Params(req.MethodPath);
            if (req.Skill != null)
            {
                FireSkill(req, p);
                return;
            }
            var key = req.MethodPath ?? string.Empty;

            Live live;
            if (_keyActiveDict.TryGetValue(key, out live) == false)
            {
                live.Angle = 0f;
            }
            live.Remain = req.Duration > 0f ? req.Duration : p.Duration;
            live.Dps = req.Dmg;
            live.Count = req.Count > 0 ? req.Count : p.Count;
            live.Radius = req.Radius > 0f ? req.Radius : p.Radius;
            if (req.Arc != 0f)
            {
                live.Angle = req.Arc;
                live.Fixed = true;
            }
            live.Source = req.Source;
            _keyActiveDict[key] = live;
        }

        private void FireSkill(WeaponFireRequest req, Preset p)
        {
            var angle = 0f;
            for(int i = _orbitList.Count - 1; i >= 0; --i)
            {
                if (_orbitList[i].Shot.Skill == req.Skill)
                {
                    angle = _orbitList[i].Angle;
                    _orbitList.RemoveAt(i);
                }
            }
            var sizeScale = req.SizeScale > 0f ? req.SizeScale : 1f;
            var hitRadius = p.HitRadius * sizeScale;
            var count = req.Count > 0 ? req.Count : 1;
            _orbitList.Add(new SkillOrbit
            {
                Shot = SkillTriggers.Begin(req),
                Sway = req.Skill.Module(SkillTriggerType.Fire, SkillModuleType.Sway),
                Count = count,
                Radius = (req.Radius > 0f ? req.Radius : p.Radius) + hitRadius,
                HitRadius = hitRadius,
                EraseRadius = p.EraseRadius * sizeScale,
                Speed = p.Speed * req.Skill.Values.Or(AugmentValueType.TurnSpeed, 1f),
                HitInterval = p.HitInterval,
                Angle = angle,
                Dmg = req.Dmg,
                VisualPath = req.VisualPath,
                Remain = req.Duration > 0f ? req.Duration : float.MaxValue,
            });
        }

        private void TickSkill(CombatContext context, DamageSystem damage, float dt)
        {
            var pl = context.PlayerState;
            var pearls = context.Augment.Skills.PearlList;
            pearls.Clear();
            for(int i = _orbitList.Count - 1; i >= 0; --i)
            {
                var orbit = _orbitList[i];
                if (context.Augment.Skills.List.Contains(orbit.Shot.Skill) == false)
                {
                    _orbitList.RemoveAt(i);
                    continue;
                }
                orbit.Time += dt;
                orbit.Remain -= dt;
                if (orbit.Remain <= 0f)
                {
                    _orbitList.RemoveAt(i);
                    continue;
                }
                orbit.Angle += dt * orbit.Speed;
                orbit.X = pl.X;
                orbit.Y = pl.Y;
                if (context.Over)
                {
                    continue;
                }
                var skill = orbit.Shot.Skill;
                var pass = skill.Module(SkillTriggerType.ShotPass, SkillModuleType.SubShot);
                for(int k = 0; k < orbit.Count; ++k)
                {
                    Place(orbit, k, out var ox, out var oy, out var a);
                    if (pass != null)
                    {
                        pearls.Add(new SkillPearl { Module = pass, X = ox, Y = oy, Radius = orbit.HitRadius });
                    }
                    Strike(context, damage, orbit, k, ox, oy, a);
                    if (SkillTriggers.TouchCircle(context, damage, orbit.Shot, ox, oy, orbit.EraseRadius) > 0)
                    {
                        SkillEffects.MarkAt(context, orbit.Shot, skill, k, orbit.VisualPath, ox, oy,
                            orbit.EraseRadius, a);
                    }
                }
            }
        }

        private static void Strike(CombatContext context, DamageSystem damage, SkillOrbit orbit, int k, float ox, float oy, float a)
        {
            for(int j = context.EnemyList.Count - 1; j >= 0; --j)
            {
                if (j >= context.EnemyList.Count)
                {
                    continue;
                }
                var e = context.EnemyList[j];
                if (CombatCollision.Hittable(e) && CombatCollision.Circle(ox, oy, orbit.HitRadius, e.X, e.Y, e.R)
                    && orbit.Ready(e.Id * MaxPearls + k))
                {
                    SkillTriggers.Hit(context, damage, orbit.Shot, e, orbit.Dmg, a);
                }
            }
        }

        private void TickSatellites(CombatContext context, DamageSystem damage, float dt)
        {
            for(int i = 0; i < _satelliteList.Count; ++i)
            {
                _satelliteList[i].Seen = false;
            }
            var cloneSkill = SkillCombos.Owner(context, SkillBreakthroughType.ShadowReleaseComboPearl);
            var main = cloneSkill != null ? Main(SkillCombos.Partner(context, SkillBreakthroughType.ShadowReleaseComboPearl)) : null;
            if (main != null)
            {
                var module = SkillCombos.Module(cloneSkill, SkillBreakthroughType.ShadowReleaseComboPearl);
                var clones = context.Augment.Skills.CloneList;
                for(int i = 0; i < clones.Count; ++i)
                {
                    if (clones[i].Shot.Skill == cloneSkill)
                    {
                        Satellite(module, clones[i], clones[i].X, clones[i].Y, main.Count, main.HitRadius, main.Speed, main.HitInterval);
                    }
                }
            }
            var pearlSkill = SkillCombos.Owner(context, SkillBreakthroughType.WishPearlComboDragon);
            if (pearlSkill != null)
            {
                var module = SkillCombos.Module(pearlSkill, SkillBreakthroughType.WishPearlComboDragon);
                var v = module.Values;
                var p = Params(pearlSkill.Data.MethodPath);
                _boltList.Clear();
                WeaponMethods.Bolts(SkillCombos.Partner(context, SkillBreakthroughType.WishPearlComboDragon), _boltList);
                for(int i = 0; i < _boltList.Count; ++i)
                {
                    Satellite(module, _boltList[i], _boltList[i].X, _boltList[i].Y, (int)v.Get(AugmentValueType.Count),
                        p.HitRadius * v.Or(AugmentValueType.BodyScale, 1f),
                        p.Speed * pearlSkill.Values.Or(AugmentValueType.TurnSpeed, 1f), p.HitInterval);
                }
            }
            for(int i = _satelliteList.Count - 1; i >= 0; --i)
            {
                var orbit = _satelliteList[i];
                if (orbit.Seen == false)
                {
                    _satelliteList.RemoveAt(i);
                    continue;
                }
                orbit.Time += dt;
                orbit.Angle += dt * orbit.Speed;
                if (context.Over)
                {
                    continue;
                }
                for(int k = 0; k < orbit.Count; ++k)
                {
                    Place(orbit, k, out var ox, out var oy, out var a);
                    Strike(context, damage, orbit, k, ox, oy, a);
                }
            }
        }

        private SkillOrbit Main(CombatSkill skill)
        {
            for(int i = 0; i < _orbitList.Count; ++i)
            {
                if (_orbitList[i].Shot.Skill == skill)
                {
                    return _orbitList[i];
                }
            }
            return null;
        }

        private void Satellite(CombatSkillModule module, object anchor, float x, float y, int count, float hitRadius,
            float speed, float hitInterval)
        {
            SkillOrbit orbit = null;
            for(int i = 0; i < _satelliteList.Count; ++i)
            {
                if (_satelliteList[i].Anchor == anchor && _satelliteList[i].Shot.Via == module)
                {
                    orbit = _satelliteList[i];
                }
            }
            if (orbit == null)
            {
                orbit = new SkillOrbit
                {
                    Anchor = anchor,
                    Shot = new SkillShot { Skill = module.Owner, Via = module, Source = module.Source },
                    Remain = float.MaxValue,
                };
                _satelliteList.Add(orbit);
            }
            orbit.Seen = true;
            orbit.X = x;
            orbit.Y = y;
            orbit.Count = count;
            orbit.HitRadius = hitRadius;
            orbit.Radius = module.Values.Get(AugmentValueType.Range) + hitRadius;
            orbit.Speed = speed;
            orbit.HitInterval = hitInterval;
            orbit.Dmg = module.Damage(AugmentValueType.Ratio);
            orbit.VisualPath = module.Data.VisualPath;
        }

        private static float Reach(SkillOrbit orbit)
        {
            if (orbit.Sway == null || orbit.Sway.Values.Get(AugmentValueType.Seconds) <= 0f)
            {
                return orbit.Radius;
            }
            var v = orbit.Sway.Values;
            return orbit.Radius + v.Get(AugmentValueType.Distance)
                * (float)Math.Sin(orbit.Time * 2.0 * Math.PI / v.Get(AugmentValueType.Seconds));
        }

        private static void Place(SkillOrbit orbit, int k, out float x, out float y, out float a)
        {
            a = WeaponCalculator.RadialAngle(orbit.Angle, k, orbit.Count);
            var reach = Reach(orbit);
            x = orbit.X + (float)Math.Cos(a) * reach;
            y = orbit.Y + (float)Math.Sin(a) * reach;
        }

        void IWeaponMethodRenderSource.Collect(List<MethodRenderItem> output)
        {
            for(int i = 0; i < _orbitList.Count; ++i)
            {
                var orbit = _orbitList[i];
                for(int k = 0; k < orbit.Count; ++k)
                {
                    Place(orbit, k, out var x, out var y, out var a);
                    output.Add(new MethodRenderItem { X = x, Y = y, Radius = orbit.EraseRadius, Glow = true });
                    SkillEffects.Track(output, orbit.Shot.Skill, k, orbit.Shot, orbit.VisualPath, x, y,
                        a + (float)(Math.PI * 0.5), orbit.HitRadius);
                    var item = new MethodRenderItem();
                    item.X = x;
                    item.Y = y;
                    item.Angle = a + (float)(Math.PI * 0.5);
                    item.Radius = orbit.HitRadius;
                    item.VisualPath = orbit.VisualPath;
                    output.Add(item);
                }
            }
            for(int i = 0; i < _satelliteList.Count; ++i)
            {
                var orbit = _satelliteList[i];
                for(int k = 0; k < orbit.Count; ++k)
                {
                    Place(orbit, k, out var x, out var y, out var a);
                    SkillEffects.Track(output, orbit, k, orbit.Shot, orbit.VisualPath, x, y,
                        a + (float)(Math.PI * 0.5), orbit.HitRadius);
                    var item = new MethodRenderItem();
                    item.X = x;
                    item.Y = y;
                    item.Angle = a + (float)(Math.PI * 0.5);
                    item.Radius = orbit.HitRadius;
                    item.VisualPath = orbit.VisualPath;
                    output.Add(item);
                }
            }
        }

        void IWeaponMethod.Tick(CombatContext context, DamageSystem damage, float dt)
        {
            TickSkill(context, damage, dt);
            TickSatellites(context, damage, dt);
            if (_keyActiveDict.Count == 0)
            {
                return;
            }

            _keyList.Clear();
            foreach (var kv in _keyActiveDict)
            {
                _keyList.Add(kv.Key);
            }

            var pl = context.PlayerState;
            for(int i = 0; i < _keyList.Count; ++i)
            {
                var key = _keyList[i];
                var live = _keyActiveDict[key];
                var p = Params(key);

                live.Remain -= dt;
                if (live.Fixed == false)
                {
                    live.Angle += dt * p.Speed;
                }

                if (live.Remain <= 0f)
                {
                    _keyActiveDict.Remove(key);
                }
                else
                {
                    _keyActiveDict[key] = live;
                }
                if (context.Over || live.Count <= 0)
                {
                    continue;
                }

                for(int k = 0; k < live.Count; ++k)
                {
                    var a = WeaponCalculator.RadialAngle(live.Angle, k, live.Count);
                    var rr0 = live.Radius > 0f ? live.Radius : p.Radius;
                    var ox = pl.X + (float)Math.Cos(a) * rr0;
                    var oy = pl.Y + (float)Math.Sin(a) * rr0;

                    for(int j = context.EnemyList.Count - 1; j >= 0; --j)
                    {
                        if (j >= context.EnemyList.Count)
                        {
                            continue;
                        }
                        var e = context.EnemyList[j];
                        if (CombatCollision.Hittable(e) && CombatCollision.Circle(ox, oy, p.HitRadius, e.X, e.Y, e.R))
                        {
                            CombatHit.DealOverTime(context, damage, e, live.Dps * dt, live.Source);
                        }
                    }
                }
            }
        }

        private Preset Params(string methodPath)
        {
            var key = methodPath ?? string.Empty;
            if (_keyParamDict.TryGetValue(key, out var p))
            {
                return p;
            }
            
            var data = GameRoot.Instance.WeaponMethodOrbitDataContainer.Get(key);
            p.Count = (int)data.Count;
            p.Radius = data.Radius;
            p.Speed = data.Speed;
            p.HitRadius = data.HitRadius;
            p.EraseRadius = data.EraseRadius;
            p.Duration = data.DurationSeconds;
            p.HitInterval = data.HitIntervalSeconds;

            _keyParamDict[key] = p;
            return p;
        }

        private struct Preset
        {
            public int Count;
            public float Radius;
            public float Speed;
            public float HitRadius;
            public float EraseRadius;
            public float Duration;
            public float HitInterval;
        }

        private class SkillOrbit
        {
            public SkillShot Shot;
            public object Anchor;
            public bool Seen;
            public CombatSkillModule Sway;
            public int Count;
            public float Radius;
            public float HitRadius;
            public float EraseRadius;
            public float Speed;
            public float Angle;
            public float X;
            public float Y;
            public float Dmg;
            public string VisualPath;
            public float HitInterval;
            public float Time;
            public float Remain;
            public readonly Dictionary<long, float> IdNextHitDict = new Dictionary<long, float>(32);

            public bool Ready(long key)
            {
                if (IdNextHitDict.TryGetValue(key, out var next) && next > Time)
                {
                    return false;
                }
                if (IdNextHitDict.Count >= PruneAt)
                {
                    Prune();
                }
                IdNextHitDict[key] = Time + HitInterval;
                return true;
            }

            private void Prune()
            {
                _expiredList.Clear();
                foreach (var kv in IdNextHitDict)
                {
                    if (kv.Value <= Time)
                    {
                        _expiredList.Add(kv.Key);
                    }
                }
                for(int i = 0; i < _expiredList.Count; ++i)
                {
                    IdNextHitDict.Remove(_expiredList[i]);
                }
            }

            private static readonly List<long> _expiredList = new List<long>(PruneAt);
        }

        private struct Live
        {
            public float Radius;
            public bool Fixed;

            public float Remain;
            public float Angle;
            public float Dps;
            public int Count;
            public string Source;
        }
    }
}
