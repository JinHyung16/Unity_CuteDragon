using System;
using Game.Core;
using System.Collections.Generic;

namespace Game.Combat
{
    public class WeaponMethodLob : IWeaponMethod, IWeaponMethodRenderSource
    {
        private Dictionary<string, Preset> _keyParamDict = new Dictionary<string, Preset>(4);

        private List<Orb> _orbList = new List<Orb>(16);

        private List<float> _pickList = new List<float>(16);

        private List<Burst> _burstList = new List<Burst>(16);

        private Dictionary<int, Motion> _idMotionDict = new Dictionary<int, Motion>(64);

        private Dictionary<int, Motion> _idNextMotionDict = new Dictionary<int, Motion>(64);

        void IWeaponMethod.Setup(CombatContext context)
        {
            _keyParamDict.Clear();
            _orbList.Clear();
            _burstList.Clear();
            _idMotionDict.Clear();
        }

        void IWeaponMethod.Fire(CombatContext context, DamageSystem damage, WeaponFireRequest req)
        {
            if (context.Over || req.Skill == null)
            {
                return;
            }

            var p = Params(req.MethodPath);
            var n = req.Count > 0 ? req.Count : Math.Max(1, p.Count);
            var size = req.SizeScale > 0f ? req.SizeScale : 1f;
            var blastR = req.BlastRadius * size;
            var flight = p.FlightSeconds / SkillTriggers.SpeedOf(req);
            _pickList.Clear();
            for(int i = 0; i < n; ++i)
            {
                var orb = new Orb();
                orb.MethodPath = req.MethodPath;
                orb.VisualPath = req.VisualPath;
                orb.Dmg = req.Dmg;
                orb.R = p.Radius * size;
                orb.BlastRadius = blastR;
                orb.Flight = flight;
                orb.Jumps = req.Jumps;
                orb.Color = req.Skill.ColorType;
                orb.Shot = SkillTriggers.Begin(req);
                if (i == 0 && req.Via == null)
                {
                    Front(context, orb, p, req.X, req.Y);
                }
                else if (req.Skill.BreakthroughSet.Contains(SkillBreakthroughType.FrostBreathIceRain))
                {
                    Scatter(context, orb, p, req.X, req.Y);
                }
                else
                {
                    Aim(context, orb, p, req.X, req.Y, i, n);
                }
                _orbList.Add(orb);
            }
        }

        void IWeaponMethod.Tick(CombatContext context, DamageSystem damage, float dt)
        {
            Track(context, dt);
            for(int i = _burstList.Count - 1; i >= 0; --i)
            {
                _burstList[i].T += dt;
                if (_burstList[i].T >= Params(_burstList[i].MethodPath).ShatterSeconds)
                {
                    _burstList.RemoveAt(i);
                }
            }
            for(int i = _orbList.Count - 1; i >= 0; --i)
            {
                var orb = _orbList[i];
                orb.T += dt;
                if (orb.T < orb.Flight)
                {
                    if (orb.Follow)
                    {
                        orb.TargetX = context.PlayerState.X;
                        orb.TargetY = context.PlayerState.Y - Params(orb.MethodPath).FallbackDistance;
                        orb.Angle = (float)Math.Atan2(orb.TargetY - orb.StartY, orb.TargetX - orb.StartX);
                    }
                    var t = orb.T / orb.Flight;
                    SkillFields.Trail(context, orb.Shot, orb.StartX + (orb.TargetX - orb.StartX) * t,
                        orb.StartY + (orb.TargetY - orb.StartY) * t);
                    continue;
                }
                if (context.Over)
                {
                    _orbList.RemoveAt(i);
                    continue;
                }
                if (orb.Jumps > 0)
                {
                    orb.Jumps--;
                    Land(context, damage, orb);
                    _pickList.Clear();
                    _pickList.Add(orb.TargetX);
                    _pickList.Add(orb.TargetY);
                    Aim(context, orb, Params(orb.MethodPath), orb.TargetX, orb.TargetY, 0, 1);
                    continue;
                }
                Shatter(context, damage, orb);
                _orbList.RemoveAt(i);
            }
        }

        private static void Land(CombatContext context, DamageSystem damage, Orb orb)
        {
            var modules = orb.Shot.Skill.ModuleList;
            for(int i = 0; i < modules.Count; ++i)
            {
                var module = modules[i];
                if (module.Data.SkillBreakthroughType != SkillBreakthroughType.FrostBreathBounce
                    || module.Data.SkillModuleType != SkillModuleType.Apply)
                {
                    continue;
                }
                var radius = module.Values.Get(AugmentValueType.Radius);
                var hit = module.Damage(AugmentValueType.Ratio);
                var enemies = context.EnemyList;
                for(int j = enemies.Count - 1; j >= 0; --j)
                {
                    if (j >= enemies.Count)
                    {
                        continue;
                    }
                    var e = enemies[j];
                    if (CombatCollision.Hittable(e) == false || CombatCollision.Circle(orb.TargetX, orb.TargetY, radius, e.X, e.Y, e.R) == false)
                    {
                        continue;
                    }
                    SkillTriggers.Hit(context, damage, orb.Shot, e, hit, orb.Angle);
                    SkillStatus.Apply(context, e, module.Data.SkillEffectType, module.Values);
                }
            }
        }

        private void Front(CombatContext context, Orb orb, Preset p, float x, float y)
        {
            orb.StartX = x;
            orb.StartY = y;
            orb.T = 0f;
            var player = context.PlayerState;
            orb.TargetX = player.X;
            orb.TargetY = player.Y - p.FallbackDistance;
            orb.Follow = true;
            _pickList.Add(orb.TargetX);
            _pickList.Add(orb.TargetY);
            orb.Angle = (float)Math.Atan2(orb.TargetY - y, orb.TargetX - x);
        }

        private void Scatter(CombatContext context, Orb orb, Preset p, float x, float y)
        {
            orb.StartX = x;
            orb.StartY = y;
            orb.T = 0f;
            var player = context.PlayerState;
            orb.TargetX = player.X + WeaponCalculator.Jitter(context.Rand01(), CombatContext.VisibleWidth * 0.8f);
            orb.TargetY = player.Y - p.FallbackDistance + WeaponCalculator.Jitter(context.Rand01(), p.FallbackDistance);
            _pickList.Add(orb.TargetX);
            _pickList.Add(orb.TargetY);
            orb.Angle = (float)Math.Atan2(orb.TargetY - y, orb.TargetX - x);
        }

        private void Aim(CombatContext context, Orb orb, Preset p, float x, float y, int index, int count)
        {
            orb.StartX = x;
            orb.StartY = y;
            orb.T = 0f;
            var player = context.PlayerState;
            if (Densest(context, player.X, player.Y, p.SearchDistance, orb.BlastRadius, orb.Flight, out var tx, out var ty) == false)
            {
                tx = player.X + (index - (count - 1) * 0.5f) * orb.BlastRadius * 2f;
                ty = player.Y - p.FallbackDistance;
            }
            orb.TargetX = tx;
            orb.TargetY = ty;
            _pickList.Add(tx);
            _pickList.Add(ty);
            orb.Angle = (float)Math.Atan2(ty - y, tx - x);
        }

        private bool Densest(CombatContext context, float px, float py, float reach, float radius, float flight, out float x, out float y)
        {
            x = 0f;
            y = 0f;
            var best = 0;
            var rr = radius * radius;
            var enemies = context.EnemyList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                var e = enemies[i];
                if (CombatCollision.Hittable(e) == false || e.Y >= py || py - e.Y > reach
                    || FieldWorld.OffView(context, e.X, e.Y, 0f))
                {
                    continue;
                }
                Predict(e, flight, out var cx, out var cy);
                if (Picked(cx, cy, rr * 4f))
                {
                    continue;
                }
                var count = 0;
                for(int j = 0; j < enemies.Count; ++j)
                {
                    var o = enemies[j];
                    if (CombatCollision.Hittable(o) == false || FieldWorld.OffView(context, o.X, o.Y, 0f))
                    {
                        continue;
                    }
                    Predict(o, flight, out var ox, out var oy);
                    if (CombatCollision.Circle(cx, cy, radius, ox, oy, o.R))
                    {
                        count++;
                    }
                }
                if (count > best)
                {
                    best = count;
                    x = cx;
                    y = cy;
                }
            }
            return best > 0;
        }

        private void Track(CombatContext context, float dt)
        {
            _idNextMotionDict.Clear();
            var enemies = context.EnemyList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                var e = enemies[i];
                var m = new Motion { X = e.X, Y = e.Y };
                if (dt > 0f && _idMotionDict.TryGetValue(e.Id, out var last))
                {
                    m.Vx = (last.Vx + (e.X - last.X) / dt) * 0.5f;
                    m.Vy = (last.Vy + (e.Y - last.Y) / dt) * 0.5f;
                }
                _idNextMotionDict[e.Id] = m;
            }
            var swap = _idMotionDict;
            _idMotionDict = _idNextMotionDict;
            _idNextMotionDict = swap;
        }

        private void Predict(Enemy e, float seconds, out float x, out float y)
        {
            x = e.X;
            y = e.Y;
            if (_idMotionDict.TryGetValue(e.Id, out var m))
            {
                x += m.Vx * seconds;
                y += m.Vy * seconds;
            }
        }

        private bool Picked(float x, float y, float rr)
        {
            for(int i = 0; i + 1 < _pickList.Count; i += 2)
            {
                var dx = _pickList[i] - x;
                var dy = _pickList[i + 1] - y;
                if (dx * dx + dy * dy < rr)
                {
                    return true;
                }
            }
            return false;
        }

        private void Shatter(CombatContext context, DamageSystem damage, Orb orb)
        {
            var shot = orb.Shot;
            var x = orb.TargetX;
            var y = orb.TargetY;
            var r = orb.BlastRadius;
            var enemies = context.EnemyList;
            for(int j = enemies.Count - 1; j >= 0; --j)
            {
                if (j >= enemies.Count)
                {
                    continue;
                }
                var e = enemies[j];
                if (CombatCollision.Hittable(e) == false || CombatCollision.Circle(x, y, r, e.X, e.Y, e.R) == false)
                {
                    continue;
                }
                var dx = e.X - x;
                var dy = e.Y - y;
                var near = SkillTriggers.Proximity(shot, (float)Math.Sqrt(dx * dx + dy * dy), r);
                SkillTriggers.Hit(context, damage, shot, e, orb.Dmg * near, orb.Angle);
            }
            _burstList.Add(new Burst { MethodPath = orb.MethodPath, X = x, Y = y, R = r, Color = orb.Color });
            SkillTriggers.Burst(context, damage, shot, x, y, r, orb.Angle, null);
        }

        void IWeaponMethodRenderSource.Collect(List<MethodRenderItem> output)
        {
            for(int i = 0; i < _burstList.Count; ++i)
            {
                var burst = _burstList[i];
                var p = Params(burst.MethodPath);
                var k = Math.Min(1f, burst.T / p.ShatterSeconds);
                output.Add(Ground(p.GroundSpritePath, burst.X, burst.Y, burst.R * (0.6f + 0.4f * k), burst.Color, p.ShatterFlashAlpha * (1f - k)));
                var length = burst.R * p.ShatterShardLength;
                for(int j = 0; j < p.ShatterCount; ++j)
                {
                    var a = (float)(Math.PI * 2.0 * j / p.ShatterCount);
                    var reach = (burst.R - length * 0.5f) * k;
                    var shard = new MethodRenderItem();
                    shard.X = burst.X + (float)Math.Cos(a) * reach;
                    shard.Y = burst.Y + (float)Math.Sin(a) * reach;
                    shard.Angle = a;
                    shard.SpritePath = p.ShatterSpritePath;
                    shard.Height = length;
                    shard.Width = length * 0.4f;
                    shard.Fade = k < 0.6f ? 1f : (1f - k) / 0.4f;
                    output.Add(shard);
                }
            }
            for(int i = 0; i < _orbList.Count; ++i)
            {
                var orb = _orbList[i];
                var p = Params(orb.MethodPath);
                var t = orb.Flight > 0f ? Math.Min(1f, orb.T / orb.Flight) : 1f;
                var lift = 4f * t * (1f - t);
                var gx = orb.StartX + (orb.TargetX - orb.StartX) * t;
                var gy = orb.StartY + (orb.TargetY - orb.StartY) * t;
                output.Add(Ground(p.TelegraphSpritePath, orb.TargetX, orb.TargetY, orb.BlastRadius, orb.Color, p.TelegraphAlpha));
                output.Add(Ground(p.GroundSpritePath, orb.TargetX, orb.TargetY, orb.BlastRadius * t, orb.Color, p.FillAlpha));
                output.Add(Ground(p.GroundSpritePath, gx, gy, orb.R * p.ShadowScale * (1f - 0.5f * lift), p.ShadowColorType, p.ShadowAlpha));
                var x = gx;
                var y = gy - p.Height * lift;
                var r = orb.R * (1f + p.LiftScale * lift);
                SkillEffects.Track(output, orb, 0, orb.Shot, orb.VisualPath, x, y, orb.Angle, r, 0f, 1f);
                var item = new MethodRenderItem();
                item.X = x;
                item.Y = y;
                item.Angle = orb.Angle;
                item.Radius = r;
                item.VisualPath = orb.VisualPath;
                item.Fade = 1f;
                output.Add(item);
            }
        }

        private static MethodRenderItem Ground(string spritePath, float x, float y, float radius, ColorType color, float alpha)
        {
            var item = new MethodRenderItem();
            item.X = x;
            item.Y = y;
            item.Width = radius * 2f;
            item.Height = radius * 2f;
            item.SpritePath = spritePath;
            item.Color = color;
            item.Tinted = true;
            item.Ground = true;
            item.Fade = alpha;
            return item;
        }

        private Preset Params(string methodPath)
        {
            var key = methodPath ?? string.Empty;
            if (_keyParamDict.TryGetValue(key, out var p))
            {
                return p;
            }

            var data = GameRoot.Instance.WeaponMethodLobDataContainer.Get(key);
            p.Count = (int)data.Count;
            p.FlightSeconds = data.FlightSeconds;
            p.Height = data.Height;
            p.LiftScale = data.LiftScale;
            p.Radius = data.Radius;
            p.SearchDistance = data.SearchDistance;
            p.FallbackDistance = data.FallbackDistance;
            p.GroundSpritePath = data.GroundSpritePath;
            p.TelegraphSpritePath = data.TelegraphSpritePath;
            p.TelegraphAlpha = data.TelegraphAlpha;
            p.FillAlpha = data.FillAlpha;
            p.ShadowColorType = data.ShadowColorType;
            p.ShadowAlpha = data.ShadowAlpha;
            p.ShadowScale = data.ShadowScale;
            p.ShatterSpritePath = data.ShatterSpritePath;
            p.ShatterCount = data.ShatterCount;
            p.ShatterSeconds = data.ShatterSeconds;
            p.ShatterShardLength = data.ShatterShardLength;
            p.ShatterFlashAlpha = data.ShatterFlashAlpha;

            _keyParamDict[key] = p;
            return p;
        }

        private struct Preset
        {
            public int Count;
            public float FlightSeconds;
            public float Height;
            public float LiftScale;
            public float Radius;
            public float SearchDistance;
            public float FallbackDistance;
            public string GroundSpritePath;
            public string TelegraphSpritePath;
            public float TelegraphAlpha;
            public float FillAlpha;
            public ColorType ShadowColorType;
            public float ShadowAlpha;
            public float ShadowScale;
            public string ShatterSpritePath;
            public int ShatterCount;
            public float ShatterSeconds;
            public float ShatterShardLength;
            public float ShatterFlashAlpha;
        }

        private struct Motion
        {
            public float X;
            public float Y;
            public float Vx;
            public float Vy;
        }

        private class Burst
        {
            public string MethodPath;
            public float X;
            public float Y;
            public float R;
            public float T;
            public ColorType Color;
        }

        private class Orb
        {
            public bool Follow;
            public string MethodPath;
            public string VisualPath;
            public float StartX;
            public float StartY;
            public float TargetX;
            public float TargetY;
            public float Angle;
            public float T;
            public float Flight;
            public float Dmg;
            public float R;
            public float BlastRadius;
            public int Jumps;
            public ColorType Color;
            public SkillShot Shot;
        }
    }
}
