using System;
using Game.Core;
using Game.System;
using Game.Utility;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Combat
{
    public class WeaponMethodLockBeam : IWeaponMethod, IWeaponMethodRenderSource
    {
        private static readonly Color DefaultColor = new Color(56 / 255f, 214 / 255f, 255 / 255f);

        private const float EffectFadeSeconds = 0.18f;
        private const float PourWidthScale = 1.5f;


        private PlayerState _sortOrigin;

        private static readonly PlayerState _originScratch = new PlayerState();

        private Dictionary<string, Preset> _keyParamDict = new Dictionary<string, Preset>(4);

        private Dictionary<string, Live> _keyActiveDict = new Dictionary<string, Live>(4);

        private List<string> _keyList = new List<string>(4);

        private global::System.Comparison<Enemy> _byDistance;

        private List<Enemy> _candidateList = new List<Enemy>(64);

        private HashSet<int> _bounceSet = new HashSet<int>();

        private List<SkillLock> _lockList = new List<SkillLock>(8);

        private List<Enemy> _lineList = new List<Enemy>(16);

        private List<float> _depthList = new List<float>(16);

        private WeaponFireRequest _rootRequest;

        private Preset _rootPreset;

        public WeaponMethodLockBeam()
        {
            _byDistance = CompareByDistance;
        }

        void IWeaponMethod.Setup(CombatContext context)
        {
            _keyParamDict.Clear();
            _keyActiveDict.Clear();
            _lockList.Clear();
            _rootRequest = default;
        }

        void IWeaponMethod.Fire(CombatContext context, DamageSystem damage, WeaponFireRequest req)
        {
            var p = Params(req.MethodPath);
            if (req.Skill != null)
            {
                FireSkill(context, damage, req, p);
                return;
            }
            var key = req.MethodPath ?? string.Empty;

            Live live;
            live.Remain = req.Duration > 0f ? req.Duration : p.Duration;
            live.Dps = req.Dmg;
            live.Beams = req.Count > 0 ? req.Count : p.Beams;
            live.Range = req.Range > 0f ? req.Range : p.Range;
            live.Source = req.Source;
            live.Color = WeaponVisualResolver.LineColor(req.VisualPath, DefaultColor);
            _keyActiveDict[key] = live;
        }

        private void FireSkill(CombatContext context, DamageSystem damage, WeaponFireRequest req, Preset p)
        {
            var pl = Origin(context, req.Skill);
            var range = req.Range > 0f ? req.Range : p.Range;
            var rangeSq = req.Skill.Data.SkillTargetType == SkillTargetType.All ? float.MaxValue : range * range;
            _candidateList.Clear();
            for(int i = 0; i < context.EnemyList.Count; ++i)
            {
                var e = context.EnemyList[i];
                if (e.Dead || e.Invuln || FieldWorld.OffView(context, e.X, e.Y, 0f))
                {
                    continue;
                }
                var dx = e.X - pl.X;
                var dy = e.Y - pl.Y;
                if (dx * dx + dy * dy < rangeSq)
                {
                    _candidateList.Add(e);
                }
            }
            if (_candidateList.Count == 0)
            {
                return;
            }
            _sortOrigin = pl;
            _candidateList.Sort(_byDistance);
            _rootRequest = req;
            _rootPreset = p;
            var m = Math.Min(Math.Max(1, req.Count), _candidateList.Count);
            for(int i = 0; i < m; ++i)
            {
                var target = _candidateList[i];
                if (target.Dead)
                {
                    continue;
                }
                Attach(context, damage, req, p, target, i, false);
            }
        }

        private void Attach(CombatContext context, DamageSystem damage, WeaponFireRequest req, Preset p, Enemy target, int slot,
            bool rooted)
        {
            var pl = Origin(context, req.Skill);
            var color = WeaponVisualResolver.LineColor(req.VisualPath, ColorHelper.Get(req.Skill.ColorType));
            var strip = WeaponVisualResolver.StripOf(req.VisualPath, out var stripScale);
            var net = Net(req.Skill);
            var netShot = net != null ? new SkillShot { Skill = req.Skill, Via = net, Source = net.Source } : null;
            {
                var shot = SkillTriggers.Begin(req);
                var angle = (float)Math.Atan2(target.Y - pl.Y, target.X - pl.X);
                _lockList.Add(new SkillLock
                {
                    TargetId = target.Id,
                    X = target.X,
                    Y = target.Y,
                    Remain = req.Duration > 0f ? req.Duration : p.Duration,
                    Tick = req.Tick,
                    Dmg = req.Dmg,
                    Width = p.Width * (req.SizeScale > 0f ? req.SizeScale : 1f),
                    Scale = req.SizeScale > 0f ? req.SizeScale : 1f,
                    Color = color,
                    Shot = shot,
                    Preset = p,
                    Strip = strip,
                    StripScale = stripScale,
                    VisualPath = req.VisualPath,
                    Slot = slot,
                    Rooted = rooted,
                    FromX = pl.X,
                    FromY = pl.Y,
                    Net = net,
                    NetShot = netShot,
                });
                Strike(context, damage, shot, target, angle, req.Dmg, p, color, req.VisualPath);
            }
        }

        private void Strike(CombatContext context, DamageSystem damage, SkillShot shot, Enemy target, float angle, float dmg,
            Preset p, Color color, string visualPath)
        {
            var strip = WeaponVisualResolver.StripOf(visualPath, out var stripScale);
            var effect = SkillEffects.Has(visualPath);
            var pl = Origin(context, shot.Skill);
            var dx = (float)Math.Cos(angle);
            var dy = (float)Math.Sin(angle);
            var reach = (target.X - pl.X) * dx + (target.Y - pl.Y) * dy;
            _lineList.Clear();
            _depthList.Clear();
            if (shot.Pierce != 0)
            {
                var length = SkillTargets.Diagonal();
                for(int i = 0; i < context.EnemyList.Count; ++i)
                {
                    var e = context.EnemyList[i];
                    if (e == target || CombatCollision.Hittable(e) == false
                        || CombatCollision.Band(pl.X, pl.Y, dx, dy, length, p.Width, e.X, e.Y, e.R) == false)
                    {
                        continue;
                    }
                    var depth = (e.X - pl.X) * dx + (e.Y - pl.Y) * dy;
                    if (depth <= reach)
                    {
                        continue;
                    }
                    var at = _depthList.Count;
                    while (at > 0 && _depthList[at - 1] > depth)
                    {
                        at--;
                    }
                    _depthList.Insert(at, depth);
                    _lineList.Insert(at, e);
                }
            }
            var tx = target.X;
            var ty = target.Y;
            var crit = SkillTriggers.Hit(context, damage, shot, target, dmg, angle);
            var extra = shot.Pierce < 0 ? _lineList.Count : Math.Min(shot.Pierce, _lineList.Count);
            for(int i = 0; i < extra; ++i)
            {
                var e = _lineList[i];
                SkillTriggers.Hit(context, damage, shot, e, dmg, angle);
                tx = e.X;
                ty = e.Y;
            }
            if (effect == false)
            {
                CombatFx.AddBeam(context, pl.X, pl.Y, tx, ty, p.Width * stripScale, p.EffectLife,
                    (byte)(color.r * 255f), (byte)(color.g * 255f), (byte)(color.b * 255f), BeamVariantType.Laser,
                    false, false, strip);
            }
            if (crit == false)
            {
                return;
            }
            var rebound = SkillTriggers.Rebound(shot, SkillTriggerType.Critical);
            if (rebound == null)
            {
                return;
            }
            _bounceSet.Clear();
            _bounceSet.Add(target.Id);
            var next = SkillTargets.Pick(context, rebound.Data.SkillTargetType, target.X, target.Y, _bounceSet);
            if (next == null)
            {
                return;
            }
            if (effect == false)
            {
                CombatFx.AddBeam(context, target.X, target.Y, next.X, next.Y, p.BounceWidth * stripScale, p.EffectLife,
                    (byte)(color.r * 255f), (byte)(color.g * 255f), (byte)(color.b * 255f), BeamVariantType.Laser,
                    false, false, strip);
            }
            SkillTriggers.Hit(context, damage, shot, next, dmg, (float)Math.Atan2(next.Y - target.Y, next.X - target.X));
        }

        private void Root(CombatContext context, DamageSystem damage)
        {
            var skill = _rootRequest.Skill;
            if (skill == null || context.Augment.Skills.List.Contains(skill) == false)
            {
                return;
            }
            skill.Locks = 0;
            for(int i = 0; i < _lockList.Count; ++i)
            {
                if (_lockList[i].Shot.Skill == skill && _lockList[i].Rooted == false)
                {
                    skill.Locks++;
                }
            }
            var field = skill.Module(SkillTriggerType.Timer, SkillModuleType.Field);
            if (field == null || context.Over)
            {
                return;
            }
            var pl = context.PlayerState;
            var radius = field.Values.Get(AugmentValueType.Radius);
            var enemies = context.EnemyList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                var e = enemies[i];
                if (CombatCollision.Hittable(e) == false || CombatCollision.Circle(pl.X, pl.Y, radius, e.X, e.Y, e.R) == false
                    || Locked(e.Id))
                {
                    continue;
                }
                Attach(context, damage, _rootRequest, _rootPreset, e, _lockList.Count, true);
            }
        }

        private bool Locked(int enemyId)
        {
            for(int i = 0; i < _lockList.Count; ++i)
            {
                if (_lockList[i].TargetId == enemyId)
                {
                    return true;
                }
            }
            return false;
        }

        private void TickSkill(CombatContext context, DamageSystem damage, float dt)
        {
            Root(context, damage);
            for(int i = _lockList.Count - 1; i >= 0; --i)
            {
                var l = _lockList[i];
                var pl = Origin(context, l.Shot.Skill);
                l.Remain -= dt;
                var target = CombatTargets.ById(context, l.TargetId);
                if (target == null || target.Dead)
                {
                    target = Retarget(context, l);
                }
                if (l.Remain <= 0f || target == null)
                {
                    _lockList.RemoveAt(i);
                    continue;
                }
                l.X = target.X;
                l.Y = target.Y;
                l.FromX = pl.X;
                l.FromY = pl.Y;
                l.Pour = l.Shot.Skill.BreakthroughSet.Contains(SkillBreakthroughType.LifeDrainThirst) && pl.Hp >= pl.MaxHp;
                if (SkillEffects.Has(l.VisualPath) == false)
                {
                    CombatFx.AddBeam(context, pl.X, pl.Y, target.X, target.Y, l.Width * l.StripScale, dt * 1.5f,
                    (byte)(l.Color.r * 255f), (byte)(l.Color.g * 255f), (byte)(l.Color.b * 255f), BeamVariantType.Laser,
                    false, false, l.Strip);
                }
                if (l.Tick <= 0f || context.Over)
                {
                    continue;
                }
                l.Elapsed += dt;
                if (l.Elapsed < l.Tick)
                {
                    continue;
                }
                l.Elapsed -= l.Tick;
                var angle = (float)Math.Atan2(target.Y - pl.Y, target.X - pl.X);
                Strike(context, damage, l.Shot, target, angle, l.Dmg, l.Preset, l.Color, l.VisualPath);
                if (l.Net != null && target.Dead == false)
                {
                    SkillFields.Link(context, l.NetShot, l.Net, target);
                }
            }
        }

        private static PlayerState Origin(CombatContext context, CombatSkill skill)
        {
            var p = context.PlayerState;
            var x = p.X;
            var y = p.Y;
            CombatSquad.Origin(context, skill.Card, ref x, ref y);
            _originScratch.X = x;
            _originScratch.Y = y - CombatMuzzle.Forward(context, ExclusiveWeapons.ElpisOf(skill.Card));
            return _originScratch;
        }

        private static CombatSkillModule Net(CombatSkill skill)
        {
            var net = skill.Module(SkillTriggerType.Hit, SkillModuleType.Field);
            return net != null && net.Values.Has(AugmentValueType.Radius) == false ? net : null;
        }

        void IWeaponMethodRenderSource.Collect(List<MethodRenderItem> output)
        {
            for(int i = 0; i < _lockList.Count; ++i)
            {
                var l = _lockList[i];
                var fade = Math.Min(1f, l.Remain / EffectFadeSeconds);
                if (l.Pour)
                {
                    SkillEffects.TrackTo(output, l, l.Slot, l.Shot, l.VisualPath, l.X, l.Y, l.FromX, l.FromY, fade,
                        l.Scale * PourWidthScale);
                    continue;
                }
                SkillEffects.TrackTo(output, l, l.Slot, l.Shot, l.VisualPath, l.FromX, l.FromY, l.X, l.Y, fade, l.Scale);
            }
        }

        private Enemy Retarget(CombatContext context, SkillLock l)
        {
            var rebound = SkillTriggers.Rebound(l.Shot, SkillTriggerType.Kill);
            if (rebound == null)
            {
                return null;
            }
            _bounceSet.Clear();
            _bounceSet.Add(l.TargetId);
            var next = SkillTargets.Pick(context, rebound.Data.SkillTargetType, l.X, l.Y, _bounceSet);
            if (next == null)
            {
                return null;
            }
            l.TargetId = next.Id;
            return next;
        }

        void IWeaponMethod.Tick(CombatContext context, DamageSystem damage, float dt)
        {
            TickSkill(context, damage, dt);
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
            for(int j = 0; j < _keyList.Count; ++j)
            {
                var key = _keyList[j];
                var live = _keyActiveDict[key];
                var p = Params(key);

                live.Remain -= dt;
                if (live.Remain <= 0f)
                {
                    _keyActiveDict.Remove(key);
                }
                else
                {
                    _keyActiveDict[key] = live;
                }
                if (context.Over || context.EnemyList.Count == 0)
                {
                    continue;
                }

                var rangeSq = live.Range > 0f ? live.Range * live.Range : p.Range * p.Range;
                _candidateList.Clear();
                for(int i = 0; i < context.EnemyList.Count; ++i)
                {
                    var e = context.EnemyList[i];
                    if (e.Dead || e.Invuln)
                    {
                        continue;
                    }
                    var dx = e.X - pl.X;
                    var dy = e.Y - pl.Y;
                    if (dx * dx + dy * dy < rangeSq)
                    {
                        _candidateList.Add(e);
                    }
                }
                if (_candidateList.Count == 0)
                {
                    continue;
                }

                _sortOrigin = pl;
                _candidateList.Sort(_byDistance);
                var m = Math.Min(live.Beams, _candidateList.Count);

                for(int i = 0; i < m; ++i)
                {
                    var e = _candidateList[i];
                    if (e.Dead)
                    {
                        continue;
                    }

                    CombatHit.DealOverTime(context, damage, e, live.Dps * dt, live.Source);
                    CombatFx.AddBeam(context, pl.X, pl.Y, e.X, e.Y, p.Width, p.EffectLife,
                        (byte)(live.Color.r * 255f), (byte)(live.Color.g * 255f), (byte)(live.Color.b * 255f),
                        BeamVariantType.Laser);

                    if (p.BurnDamagePerSecond > 0f)
                    {
                        SkillStatus.Burn(context, e, live.Source);
                    }
                    if (p.Bounce > 0)
                    {
                        Bounce(context, damage, e, live, p, dt);
                    }
                }
            }
        }

        private void Bounce(CombatContext context, DamageSystem damage, Enemy from, Live live, Preset p, float dt)
        {
            var fx = from.X;
            var fy = from.Y;
            var dmg = live.Dps * p.BounceDamageFraction;
            var rangeSq = p.BounceRange * p.BounceRange;

            _bounceSet.Clear();
            _bounceSet.Add(from.Id);

            for(int b = 0; b < p.Bounce; ++b)
            {
                Enemy best = null;
                var bd = rangeSq;
                for(int i = 0; i < context.EnemyList.Count; ++i)
                {
                    var o = context.EnemyList[i];
                    if (o.Dead || o.Invuln || _bounceSet.Contains(o.Id))
                    {
                        continue;
                    }
                    var dx = o.X - fx;
                    var dy = o.Y - fy;
                    var d = dx * dx + dy * dy;
                    if (d < bd)
                    {
                        bd = d;
                        best = o;
                    }
                }
                if (best == null)
                {
                    return;
                }

                _bounceSet.Add(best.Id);
                CombatFx.AddBeam(context, fx, fy, best.X, best.Y, p.BounceWidth, p.EffectLife,
                    (byte)(live.Color.r * 255f), (byte)(live.Color.g * 255f), (byte)(live.Color.b * 255f),
                    BeamVariantType.Laser);
                fx = best.X;
                fy = best.Y;
                CombatHit.DealOverTime(context, damage, best, dmg * dt, live.Source);
                dmg *= p.BounceFalloff;
            }
        }

        private Preset Params(string methodPath)
        {
            var key = methodPath ?? string.Empty;
            if (_keyParamDict.TryGetValue(key, out var p))
            {
                return p;
            }
            
            var data = GameRoot.Instance.WeaponMethodLockBeamDataContainer.Get(key);
            p.Beams = (int)data.BeamCount;
            p.Range = data.Range;
            p.Duration = data.DurationSeconds;
            p.Width = data.Width;
            p.EffectLife = data.EffectLifeSeconds;
            p.BurnDuration = data.BurnSeconds;
            p.BurnDamagePerSecond = data.BurnDamagePerSecond;
            p.Bounce = (int)data.BounceCount;
            p.BounceRange = data.BounceSearchRange;
            p.BounceDamageFraction = data.BounceDamageFraction;
            p.BounceFalloff = data.BounceFalloff;
            p.BounceWidth = data.BounceWidth;

            _keyParamDict[key] = p;
            return p;
        }

        private int CompareByDistance(Enemy a, Enemy b)
        {
            return Dist2(a, _sortOrigin).CompareTo(Dist2(b, _sortOrigin));
        }

        private float Dist2(Enemy e, PlayerState p)
        {
            var dx = e.X - p.X;
            var dy = e.Y - p.Y;
            return dx * dx + dy * dy;
        }

        private struct Preset
        {
            public int Beams;
            public float Range;
            public float Duration;
            public float Width;
            public float EffectLife;
            public float BurnDuration;
            public float BurnDamagePerSecond;
            public int Bounce;
            public float BounceRange;
            public float BounceDamageFraction;
            public float BounceFalloff;
            public float BounceWidth;
        }

        private class SkillLock
        {
            public bool Rooted;
            public bool Pour;
            public int TargetId;
            public float X;
            public float Y;
            public float Remain;
            public float Tick;
            public float Elapsed;
            public float Dmg;
            public float Width;
            public Color Color;
            public SkillShot Shot;
            public Preset Preset;
            public string Strip;
            public float StripScale;
            public string VisualPath;
            public int Slot;
            public float FromX;
            public float FromY;
            public CombatSkillModule Net;
            public SkillShot NetShot;
            public float Scale;
        }

        private struct Live
        {
            public float Remain;
            public float Dps;
            public int Beams;
            public float Range;
            public string Source;
            public Color Color;
        }
    }
}
