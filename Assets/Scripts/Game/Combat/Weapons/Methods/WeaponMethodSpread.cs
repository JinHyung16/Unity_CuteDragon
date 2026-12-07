using System;
using Game.Core;
using System.Collections.Generic;

namespace Game.Combat
{
    public class WeaponMethodSpread : IWeaponMethod
    {
        private struct Preset
        {
            public int Count;
            public float Arc;
            public float Speed;
            public float Radius;
            public float BurstSeconds;
            public float BurstRate;
            public float ArcGrow;
            public float HomingTurnRate;
            public float HomingSeconds;
            public float HomingRange;
            public float StraightDistance;
            public float TurnSeconds;
        }

        private struct Burst
        {
            public string MethodPath;
            public string Source;
            public float Angle;
            public float Dmg;
            public float Speed;
            public int Count;
            public float Remaining;
            public float Accum;
            public float Arc;
            public int Pierce;
            public bool Explosive;
        }
        
        private Dictionary<string, Preset> _keyParamDict = new Dictionary<string, Preset>(4);
        private List<Burst> _burstList = new List<Burst>(4);

        void IWeaponMethod.Setup(CombatContext context)
        {
            _keyParamDict.Clear();
            _burstList.Clear();
        }

        void IWeaponMethod.Fire(CombatContext context, DamageSystem damage, WeaponFireRequest req)
        {
            if (context.Over)
            {
                return;
            }

            var p = Params(req.MethodPath);
            var n = req.Count > 0 ? req.Count : p.Count;
            if (n <= 0)
            {
                return;
            }

            var speed = (req.Speed > 0f ? req.Speed : p.Speed) * SkillTriggers.SpeedOf(req);
            if (req.Skill != null)
            {
                SkillEffects.Cast(context, req.Skill, req.X, req.Y, req.Angle);
                SkillVolley(context, p, req, n, speed,
                    req.Arc > 0f ? req.Arc : p.Arc);
                return;
            }
            Volley(context, p, req, n, speed, req.Arc > 0f ? req.Arc : p.Arc);

            if (p.BurstSeconds > 0f && p.BurstRate > 0f)
            {
                Burst burst;
                burst.MethodPath = req.MethodPath;
                burst.Source = req.Source;
                burst.Angle = req.Angle;
                burst.Dmg = req.Dmg;
                burst.Speed = speed;
                burst.Count = n;
                burst.Remaining = p.BurstSeconds;
                burst.Accum = 0f;
                burst.Arc = p.Arc;
                burst.Pierce = req.PierceCount;
                burst.Explosive = req.Explosive;
                _burstList.Add(burst);
            }
        }

        void IWeaponMethod.Tick(CombatContext context, DamageSystem damage, float dt)
        {
            if (_burstList.Count == 0 || context.Over)
            {
                return;
            }

            for(int i = _burstList.Count - 1; i >= 0; --i)
            {
                var burst = _burstList[i];
                var p = Params(burst.MethodPath);
                burst.Remaining -= dt;
                burst.Arc += p.ArcGrow * dt;
                burst.Accum += dt * p.BurstRate;

                while (burst.Accum >= 1f)
                {
                    burst.Accum -= 1f;
                    var req = new WeaponFireRequest();
                    req.X = context.PlayerState.X;
                    req.Y = context.PlayerState.Y;
                    req.Angle = burst.Angle;
                    req.Dmg = burst.Dmg;
                    req.Source = burst.Source;
                    req.PierceCount = burst.Pierce;
                    req.Explosive = burst.Explosive;
                    Volley(context, p, req, burst.Count, burst.Speed, burst.Arc);
                }

                if (burst.Remaining <= 0f)
                {
                    _burstList.RemoveAt(i);
                    continue;
                }
                
                _burstList[i] = burst;
            }
        }

        private void SkillVolley(CombatContext context, Preset p, WeaponFireRequest req, int n, float speed, float arc)
        {
            var radius = (req.Radius > 0f ? req.Radius : p.Radius) * (req.SizeScale > 0f ? req.SizeScale : 1f);
            var sway = req.Skill.Module(SkillTriggerType.Fire, SkillModuleType.Sway);
            var bonus = SkillTriggers.ArcBonus(req);
            var v = req.Skill.Branch;
            var walls = (int)v.Get(AugmentValueType.Bounce);
            var straight = v.Has(AugmentValueType.StraightDistance) ? v.Get(AugmentValueType.StraightDistance) : p.StraightDistance;
            var push = req.Skill.Module(SkillTriggerType.Fire, SkillModuleType.Grow);
            for(int i = 0; i < n; ++i)
            {
                var a = WeaponCalculator.FanAngle(req.Angle, i, n, arc);
                var center = push != null && n % 2 == 1 && i == n / 2;
                var pr = SkillTriggers.Shoot(context, req, SkillTriggers.Begin(req), req.X, req.Y,
                    straight > 0f ? req.Angle : a, speed,
                    req.Dmg * SkillTriggers.ArcScale(bonus, a - req.Angle), DeployWeapons.FlyOff,
                    center ? radius * push.Values.Get(AugmentValueType.CenterScale) : radius);
                if (center)
                {
                    pr.Shot.Push = push.Values.Get(AugmentValueType.Distance);
                }
                if (straight > 0f)
                {
                    pr.BendAt = straight;
                    pr.BendSeconds = p.TurnSeconds;
                    pr.BendFrom = req.Angle;
                    pr.BendTo = a;
                    pr.BendT = 0f;
                }
                if (walls > 0)
                {
                    pr.Shot.Walls = walls;
                    pr.Shot.WallGrowth = v.Get(AugmentValueType.GrowthRatio);
                }
                else
                {
                    pr.Shot.FlyGrowth = v.Get(AugmentValueType.GrowthRatio);
                }
                if (sway != null && sway.Values.Get(AugmentValueType.Seconds) > 0f)
                {
                    pr.Parametric = true;
                    pr.OriginX = pr.X;
                    pr.OriginY = pr.Y;
                    pr.Age = 0f;
                    pr.BaseRadius = radius;
                    pr.BaseAngle = a;
                    pr.Motion.Speed = speed;
                    pr.Life = speed > 0f ? SkillTargets.Diagonal() / speed : 0f;
                    pr.Motion.SineAmplitude = sway.Values.Get(AugmentValueType.Distance);
                    pr.Motion.SineFrequency = (float)(2.0 * Math.PI) / sway.Values.Get(AugmentValueType.Seconds);
                    pr.Motion.SinePhase = i * (float)Math.PI;
                }
                if (p.HomingTurnRate > 0f)
                {
                    pr.Motion.HomingTurnRate = p.HomingTurnRate;
                    pr.Motion.HomingRange = p.HomingRange;
                    pr.Life = p.HomingSeconds;
                }
            }
        }

        private void Volley(CombatContext context, Preset p, WeaponFireRequest req, int n, float speed, float arc)
        {
            var bx = -(float)Math.Cos(req.Angle);
            var by = -(float)Math.Sin(req.Angle);
            for(int i = 0; i < n; ++i)
            {
                var a = WeaponCalculator.FanAngle(req.Angle, i, n, arc);
                var back = WeaponCalculator.ColumnBackset(req.ColumnStagger, i, n);
                DeployWeapons.AddAllyShot(context, req.X + bx * back, req.Y + by * back, a, speed, req.Dmg, DeployWeapons.FlyOff,
                    (req.Radius > 0f ? req.Radius : p.Radius) * (req.SizeScale > 0f ? req.SizeScale : 1f),
                    req.Source, req.PierceCount, req.Explosive, req.Side, req.Drone,
                    0f, 0f, 0f, req.CritChance, req.CritMultiplier, 0f);
            }
        }

        private Preset Params(string methodPath)
        {
            var key = methodPath ?? string.Empty;
            if (_keyParamDict.TryGetValue(key, out var p))
            {
                return p;
            }
            
            var data = GameRoot.Instance.WeaponMethodSpreadDataContainer.Get(key);
            p.Count = data.Count;
            p.Arc = data.Arc;
            p.Speed = data.Speed;
            p.Radius = data.Radius;
            p.BurstSeconds = data.BurstSeconds;
            p.BurstRate = data.BurstRate;
            p.ArcGrow = data.ArcGrow;
            p.HomingTurnRate = data.HomingTurnRate;
            p.HomingSeconds = data.HomingSeconds;
            p.HomingRange = data.HomingRange;
            p.StraightDistance = data.StraightDistance;
            p.TurnSeconds = data.TurnSeconds;

            _keyParamDict[key] = p;
            return p;
        }
    }
}
