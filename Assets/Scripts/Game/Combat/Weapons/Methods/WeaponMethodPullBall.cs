using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Combat
{
    public class WeaponMethodPullBall : IWeaponMethod, IWeaponMethodRenderSource
    {
        private const int PhaseCurve = 0;

        private const int PhaseHeld = 1;

        private const int PhaseStraight = 2;

        private Dictionary<string, Preset> _keyParamDict = new Dictionary<string, Preset>(4);

        private List<MethodBolt> _ballList = new List<MethodBolt>(4);

        private List<CombatSkillModule> _spentList = new List<CombatSkillModule>(2);

        private List<Enemy> _crowdList = new List<Enemy>(3);

        void IWeaponMethod.Setup(CombatContext context)
        {
            _keyParamDict.Clear();
            for(int i = 0; i < _ballList.Count; ++i)
            {
                context.Pools.Release(_ballList[i]);
            }
            _ballList.Clear();
        }

        void IWeaponMethod.Fire(CombatContext context, DamageSystem damage, WeaponFireRequest req)
        {
            if (context.Over || req.Skill == null)
            {
                return;
            }
            var p = Params(req.MethodPath);
            var speed = p.Speed * SkillTriggers.SpeedOf(req);
            var n = req.Count > 0 ? req.Count : 1;
            var forward = SkillTargets.Forward;
            var sideX = -(float)Math.Sin(forward);
            var sideY = (float)Math.Cos(forward);
            var gather = req.Skill.Module(SkillTriggerType.Fire, SkillModuleType.Gather);
            var crowdRadius = gather != null ? gather.Values.Get(AugmentValueType.Radius) : req.Radius;
            _crowdList.Clear();
            for(int i = 0; i < n; ++i)
            {
                var gap = (i - (n - 1) * 0.5f) * p.Gap;
                var a = req.Angle + WeaponCalculator.FanAngle(0f, i, n, req.Arc);
                var b = context.Pools.MethodBolts.Get();
                b.MethodPath = req.MethodPath;
                b.VisualPath = req.VisualPath;
                b.Source = req.Source;
                b.X = req.X + sideX * gap;
                b.Y = req.Y + sideY * gap;
                b.Angle = a;
                b.Vx = (float)Math.Cos(a) * speed;
                b.Vy = (float)Math.Sin(a) * speed;
                b.Speed = speed;
                b.R = (req.Radius > 0f ? req.Radius : p.Radius) * (req.SizeScale > 0f ? req.SizeScale : 1f);
                b.Dmg = req.Dmg;
                b.Shot = SkillTriggers.Begin(req);
                var crowd = req.Via == null ? SkillTargets.Densest(context, crowdRadius, _crowdList) : null;
                if (crowd != null)
                {
                    _crowdList.Add(crowd);
                    Aim(b, crowd.X, crowd.Y, forward);
                }
                else
                {
                    b.Phase = PhaseStraight;
                }
                _ballList.Add(b);
            }
        }

        void IWeaponMethod.Tick(CombatContext context, DamageSystem damage, float dt)
        {
            for(int i = _ballList.Count - 1; i >= 0; --i)
            {
                var b = _ballList[i];
                if (context.Augment.Skills.List.Contains(b.Shot.Skill) == false)
                {
                    Release(context, i);
                    continue;
                }
                b.Spin += dt;
                var pace = SkillTriggers.Crowd(context, b.Shot, b.X, b.Y, b.R);
                if (b.Phase == PhaseHeld)
                {
                    b.Life -= dt;
                    if (b.Life <= 0f)
                    {
                        b.Phase = PhaseStraight;
                    }
                }
                else if (b.Phase == PhaseCurve)
                {
                    Curve(b, dt * pace);
                }
                else
                {
                    b.X += b.Vx * dt * pace;
                    b.Y += b.Vy * dt * pace;
                    Zigzag(b, dt * pace);
                }
                if (context.Over)
                {
                    Release(context, i);
                    continue;
                }
                Timers(context, damage, b);
                SkillFields.Trail(context, b.Shot, b.X, b.Y);
                if ((b.Phase != PhaseHeld && FieldWorld.Leaving(context, b.X, b.Y, b.Vx, b.Vy, 0f))
                    || (b.Vy < 0f && b.Y <= FieldWorld.EnemyLineY(context)
                        && b.Shot.Skill.Module(SkillTriggerType.End, SkillModuleType.SubShot) != null))
                {
                    Close(context, damage, b);
                    Release(context, i);
                    continue;
                }
                SkillTriggers.Gather(context, b.Shot, b.X, b.Y, b.Speed, dt);
                SkillTriggers.Splash(context, damage, b.Shot, b.X, b.Y, b.R, b.Dmg * dt, null, true);
                SkillTriggers.TouchCircle(context, damage, b.Shot, b.X, b.Y, Params(b.MethodPath).Radius);
            }
            for(int i = 0; i < _spentList.Count; ++i)
            {
                _spentList[i].Counter = 0;
            }
            _spentList.Clear();
        }

        private static void Aim(MethodBolt b, float x, float y, float forward)
        {
            var dx = x - b.X;
            var dy = y - b.Y;
            var d = (float)Math.Sqrt(dx * dx + dy * dy);
            b.StartX = b.X;
            b.StartY = b.Y;
            b.AimX = x;
            b.AimY = y;
            b.CurveX = b.X + (float)Math.Cos(forward) * d * 0.5f;
            b.CurveY = b.Y + (float)Math.Sin(forward) * d * 0.5f;
            b.CurveLength = Math.Max(1f, (d + d * 0.5f + WeaponCalculator.Length(x - b.CurveX, y - b.CurveY)) * 0.5f);
            b.CurveT = 0f;
            b.Phase = PhaseCurve;
            Steer(b, b.CurveX - b.X, b.CurveY - b.Y);
        }

        private void Curve(MethodBolt b, float dt)
        {
            b.CurveT = Math.Min(1f, b.CurveT + b.Speed * dt / b.CurveLength);
            var t = b.CurveT;
            var u = 1f - t;
            b.X = u * u * b.StartX + 2f * u * t * b.CurveX + t * t * b.AimX;
            b.Y = u * u * b.StartY + 2f * u * t * b.CurveY + t * t * b.AimY;
            Steer(b, u * (b.CurveX - b.StartX) + t * (b.AimX - b.CurveX), u * (b.CurveY - b.StartY) + t * (b.AimY - b.CurveY));
            if (t < 1f)
            {
                return;
            }
            Steer(b, b.AimX - b.CurveX, b.AimY - b.CurveY);
            if (b.Shot.Skill.BreakthroughSet.Contains(SkillBreakthroughType.TornadoStay))
            {
                b.Phase = PhaseHeld;
                b.Life = b.Shot.Skill.Branch.Get(AugmentValueType.HoldSeconds);
                return;
            }
            b.Phase = PhaseStraight;
        }

        private static void Steer(MethodBolt b, float dx, float dy)
        {
            var d = WeaponCalculator.LengthOrOne(dx, dy);
            b.Angle = (float)Math.Atan2(dy, dx);
            b.Vx = dx / d * b.Speed;
            b.Vy = dy / d * b.Speed;
        }

        private void Timers(CombatContext context, DamageSystem damage, MethodBolt b)
        {
            var modules = b.Shot.Skill.ModuleList;
            for(int k = 0; k < modules.Count; ++k)
            {
                var module = modules[k];
                if (module.Counter <= 0 || module.Data.SkillTriggerType != SkillTriggerType.Timer
                    || module.Data.SkillModuleType != SkillModuleType.SubShot || b.Shot.Via == module)
                {
                    continue;
                }
                if (string.IsNullOrEmpty(module.Data.MethodPath))
                {
                    Scatter(context, damage, b, module);
                }
                else
                {
                    SkillTriggers.FireModule(context, damage, module, b.X, b.Y,
                        WeaponCalculator.FullCircleAngle(context.Rand01()), b.Dmg, null);
                }
                if (_spentList.Contains(module) == false)
                {
                    _spentList.Add(module);
                }
            }
        }

        private static void Zigzag(MethodBolt b, float dt)
        {
            var sway = b.Shot.Skill.Module(SkillTriggerType.Fire, SkillModuleType.Sway);
            if (sway == null || sway.Values.Get(AugmentValueType.Seconds) <= 0f)
            {
                return;
            }
            var w = (float)(2.0 * Math.PI) / sway.Values.Get(AugmentValueType.Seconds);
            var before = (float)Math.Sin(b.Time * w);
            b.Time += dt;
            var slide = ((float)Math.Sin(b.Time * w) - before) * sway.Values.Get(AugmentValueType.Distance);
            b.X += -(float)Math.Sin(b.Angle) * slide;
            b.Y += (float)Math.Cos(b.Angle) * slide;
        }

        private void Scatter(CombatContext context, DamageSystem damage, MethodBolt b, CombatSkillModule leaf)
        {
            var v = leaf.Values;
            var n = (int)v.Get(AugmentValueType.Count);
            var bonus = v.Get(AugmentValueType.ArcBonus);
            var width = Params(b.MethodPath).Radius;
            for(int k = 0; k < n; ++k)
            {
                var offset = WeaponCalculator.FanAngle(0f, k, n, v.Get(AugmentValueType.Arc));
                SkillTriggers.Slash(context, damage, leaf, b.X, b.Y, b.Angle + offset, SkillTargets.Diagonal(), width,
                    leaf.Damage(AugmentValueType.Ratio) * SkillTriggers.ArcScale(bonus, offset), 0f, BeamVariantType.Laser);
            }
        }

        private void Close(CombatContext context, DamageSystem damage, MethodBolt b)
        {
            SkillEffects.Pop(context, b.Shot, b, b.VisualPath, b.X, b.Y, b.R, SkillTargets.Forward);
            SkillTriggers.Burst(context, damage, b.Shot, b.X, b.Y, b.R, SkillTargets.Forward, null);
            SkillTriggers.End(context, damage, b.Shot, b.X, b.Y, SkillTargets.Forward);
        }

        private void Release(CombatContext context, int index)
        {
            context.Pools.Release(_ballList[index]);
            _ballList.RemoveAt(index);
        }

        void IWeaponMethodRenderSource.Collect(List<MethodRenderItem> output)
        {
            for(int i = 0; i < _ballList.Count; ++i)
            {
                var b = _ballList[i];
                SkillEffects.Track(output, b, 0, b.Shot, b.VisualPath, b.X, b.Y, SkillTargets.Forward, b.R);
                var p = Params(b.MethodPath);
                var item = new MethodRenderItem();
                item.X = b.X;
                item.Y = b.Y;
                item.Angle = SkillTargets.Forward + (float)Math.Sin(b.Spin * p.SwaySpeed) * p.SwayAngle;
                item.Radius = b.R;
                item.VisualPath = b.VisualPath;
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
            var data = GameRoot.Instance.WeaponMethodPullBallDataContainer.Get(key);
            p.Speed = data.Speed;
            p.Radius = data.Radius;
            p.Gap = data.Gap;
            p.LaunchScale = data.LaunchScale;
            p.SwaySpeed = data.SwaySpeed;
            p.SwayAngle = data.SwayAngle;
            _keyParamDict[key] = p;
            return p;
        }

        private struct Preset
        {
            public float Speed;
            public float Radius;
            public float Gap;
            public float LaunchScale;
            public float SwaySpeed;
            public float SwayAngle;
        }
    }
}
