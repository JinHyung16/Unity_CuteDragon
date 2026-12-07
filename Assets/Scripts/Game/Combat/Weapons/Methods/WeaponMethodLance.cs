using System;
using Game.Core;
using System.Collections.Generic;

namespace Game.Combat
{
    public class WeaponMethodLance : IWeaponMethod, IWeaponMethodRenderSource
    {
        private Dictionary<string, Preset> _keyParamDict = new Dictionary<string, Preset>(4);

        private List<MethodBolt> _lanceList = new List<MethodBolt>(24);

        void IWeaponMethod.Setup(CombatContext context)
        {
            _keyParamDict.Clear();
            for(int i = 0; i < _lanceList.Count; ++i)
            {
                context.Pools.Release(_lanceList[i]);
            }
            _lanceList.Clear();
        }

        void IWeaponMethod.Fire(CombatContext context, DamageSystem damage, WeaponFireRequest req)
        {
            if (context.Over)
            {
                return;
            }

            var p = Params(req.MethodPath);
            var n = req.Count > 0 ? req.Count : p.Count;
            var arc = req.Arc > 0f ? req.Arc : p.Spread;
            var width = req.Width > 0f ? req.Width : p.Width;
            if (req.Skill == null || req.Width <= 0f)
            {
                width *= req.SizeScale > 0f ? req.SizeScale : 1f;
            }

            for(int i = 0; i < n; ++i)
            {
                var a = WeaponCalculator.FanAngle(req.Angle, i, n, arc);
                var b = context.Pools.MethodBolts.Get();
                b.MethodPath = req.MethodPath;
                b.VisualPath = req.VisualPath;
                b.SpritePath = req.SpritePath;
                b.Length = req.ShotLength;
                b.WidthScale = req.ShotWidthScale;
                b.Source = req.Source;
                b.X = req.X;
                b.Y = req.Y;
                b.Angle = a;
                b.Speed = (req.Speed > 0f ? req.Speed : p.Speed);
                b.Shot = SkillTriggers.Begin(req);
                b.Dmg = req.Dmg;
                b.Width = width;
                b.Traveled = 0f;
                b.HitSet = context.Pools.GetHitSet();
                if (ElpisAttack.IsMainShot(req.Source))
                {
                    b.Main = true;
                }
                _lanceList.Add(b);
            }
        }

        void IWeaponMethod.Tick(CombatContext context, DamageSystem damage, float dt)
        {
            for(int i = _lanceList.Count - 1; i >= 0; --i)
            {
                var b = _lanceList[i];
                var p = Params(b.MethodPath);

                var step = b.Speed * dt;
                var dx = (float)Math.Cos(b.Angle);
                var dy = (float)Math.Sin(b.Angle);

                b.Traveled += step;
                b.X += dx * step;
                b.Y += dy * step;

                if (context.Over == false)
                {
                    var back = step + p.HitBack;
                    var backX = b.X - dx * back;
                    var backY = b.Y - dy * back;
                    for(int j = context.EnemyList.Count - 1; j >= 0; --j)
                    {
                        if (j >= context.EnemyList.Count)
                        {
                            continue;
                        }
                        var e = context.EnemyList[j];
                        if (CombatCollision.Hittable(e) == false || b.HitSet.Contains(e.Id)
                            || CombatCollision.Band(backX, backY, dx, dy, back + p.HitFront, b.Width, e.X, e.Y, e.R) == false)
                        {
                            continue;
                        }

                        b.HitSet.Add(e.Id);
                        if (b.Shot != null)
                        {
                            SkillTriggers.Hit(context, damage, b.Shot, e, b.Dmg, b.Angle);
                            continue;
                        }
                        if (b.Main == false)
                        {
                            CombatHit.Strike(context, damage, e, b.Dmg, b.Source);
                            continue;
                        }
                        var dmg = b.Dmg;
                        var crit = CombatHit.RollCritical(context, ref dmg);
                        damage.HurtEnemy(e, dmg, 999, b.Source, crit, true);
                        CombatHit.Flash(context, e, b.Angle);
                        if (e.Hp <= 0f && e.Dead == false)
                        {
                            damage.KillEnemy(e);
                        }
                    }
                }

                if (FieldWorld.Leaving(context, b.X - dx * b.Length, b.Y - dy * b.Length, dx, dy, b.Width))
                {
                    context.Pools.Release(b);
                    _lanceList.RemoveAt(i);
                }
            }
        }

        void IWeaponMethodRenderSource.Collect(List<MethodRenderItem> output)
        {
            for(int i = 0; i < _lanceList.Count; ++i)
            {
                var e = _lanceList[i];
                var item = new MethodRenderItem();
                item.X = e.X;
                item.Y = e.Y;
                item.Angle = e.Angle;
                item.Radius = e.Width;
                item.VisualPath = e.VisualPath;
                item.SpritePath = e.SpritePath;
                item.Length = e.Length;
                item.WidthScale = e.WidthScale;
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
            
            var data = GameRoot.Instance.WeaponMethodLanceDataContainer.Get(key);
            p.Count = (int)data.Count;
            p.Speed = data.Speed;
            p.Width = data.Width;
            p.Spread = data.Spread;
            p.HitBack = data.HitBackLength;
            p.HitFront = data.HitFrontLength;

            _keyParamDict[key] = p;
            return p;
        }

        private struct Preset
        {
            public int Count;
            public float Speed;
            public float Width;
            public float Spread;
            public float HitBack;
            public float HitFront;
        }
    }
}
