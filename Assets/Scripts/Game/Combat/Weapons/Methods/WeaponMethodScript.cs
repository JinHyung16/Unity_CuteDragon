using System;
using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using Game.Utility;

namespace Game.Combat
{
    public class WeaponMethodScript : IWeaponMethod
    {
        private class Method
        {
            public bool Valid;

            public int ShotCount;
            public float SpreadAngle;
            public float SpreadGrowPerShot;
            public float AimOffsetAngle;
            public float AngleStepPerShot;
            public float SweepAngleValue;
            public float SweepSpeed;
            public int BarrelPairs;
            public float BarrelGap;
            public float BarrelStep;
            public float BarrelPhaseStep;
            public MethodOriginType OriginMode;
            public float OriginSpread;
            public float OriginInset;
            public float OriginConvergeDistance;
            public MethodAimType AimMode;
            public float AimLeadSeconds;
            public float AimRange;
            public float AimLineLength;
            public MethodEmitType EmitKind;
            public float EmitWidth;
            public float EmitAngle;
            public float EmitLength;
            public float EmitDuration;
            public float EmitGrowSpeed;
            public float EmitNoiseAmplitude;
            public float EmitNoiseFrequency;
            public float LifeSeconds;
            public string OnDeathWeaponCode;
            public string CarryWeaponCode;
            public float CarryInterval;

            public string VisualName;
            public string ChildWeapon;
            public string Handler;
            public List<MoveFormationData> FormationList;

            public float JitterSpeedFraction;
            public float JitterAngleSpan;

            public string StageNextMethodPath;
            public string StageSpawnCode;

            public float Speed;

            public Modify Damage;
            public Modify ShotCountModify;
            public Modify SpeedModify;
            public Modify SizeModify;
            public Modify LifeModify;

            public MoveMotion Move;
        }

        private class Repeat
        {
            public string MethodPath;
            public string VisualPath;
            public DamageSystem Damage;
            public float Interval;
            public int Shot;
        }

        private class Run
        {
            public WeaponScriptEntry Entry;
            public WeaponScriptAction Action;
            public int Level;
            public float Elapsed;
            public WeaponFireRequest Request;
            public DamageSystem Damage;
            public Dictionary<string, float> KeyMoveOverrideDict;
            public Dictionary<string, float> KeyStageNextDict;
            public bool StageKeepHeading;
        }

        private List<Run> _runList = new List<Run>(8);

        private Dictionary<string, float> _keyStageNextDict;

        private bool _stageKeepHeading;

        private Stack<Run> _idleRunStack = new Stack<Run>(8);
        private List<Repeat> _repeatList = new List<Repeat>(8);

        private Stack<Repeat> _idleRepeatStack = new Stack<Repeat>(8);

        private List<MethodField> _fieldList = new List<MethodField>(16);

        private List<FireSlot> _slotList = new List<FireSlot>(16);

        private float _fixedStep = 0;
        
        private float _accumulator;

        private float _clock;

        private Dictionary<string, int> _keyShotCountDict = new Dictionary<string, int>(8);

        private int _noiseSeed;

        void IWeaponMethod.Setup(CombatContext context)
        {
            
            for(int i = 0; i < _runList.Count; ++i)
            {
                _idleRunStack.Push(_runList[i]);
            }
            _runList.Clear();
            
            for(int i = 0; i < _repeatList.Count; ++i)
            {
                _idleRepeatStack.Push(_repeatList[i]);
            }
            _repeatList.Clear();
            
            for(int i = 0; i < _fieldList.Count; ++i)
            {
                context.Pools.Release(_fieldList[i]);
            }
            
            _fieldList.Clear();
            _keyShotCountDict.Clear();
            _accumulator = 0f;
            _clock = 0f;
            _noiseSeed = 0;

            if (_fixedStep <= 0)
            {
                _fixedStep = GameRoot.Instance.ConstantDataContainer.GetFloat(ConstantType.CombatPatternFixedStep);
            }
        }

        void IWeaponMethod.Fire(CombatContext context, DamageSystem damage, WeaponFireRequest req)
        {
            if (context.Over)
            {
                return;
            }

            if (string.IsNullOrEmpty(req.MasterCode))
            {
                Log.Error("[WeaponMethodScript] 액션 스크립트 없이 들어왔다 — MasterCode 가 비었다");
                return;
            }

            var entry = ActionScript.ActionScriptReader.Load<WeaponScriptEntry>("Weapon", req.MasterCode);
            if (entry == null)
            {
                Log.Error("[WeaponMethodScript] 액션 스크립트가 없다: " + req.MasterCode);
                return;
            }
            var action = entry.Action(entry.Initial);
            if (action == null)
            {
                return;
            }

            var run = _idleRunStack.Count > 0 ? _idleRunStack.Pop() : new Run();
            run.Entry = entry;
            run.Action = action;
            run.Level = req.Level > 0 ? req.Level : 1;
            run.Elapsed = 0f;
            run.Request = req;
            run.Damage = damage;
            run.KeyMoveOverrideDict = null;
            _runList.Add(run);

            if (action.Length <= 0f)
            {
                EmitWindow(context, run, 0f, float.MaxValue);
                run.Action = null;
            }
        }

        void IWeaponMethod.Tick(CombatContext context, DamageSystem damage, float dt)
        {
            var step = _fixedStep;
            _accumulator += dt;
            while (_accumulator >= step)
            {
                _accumulator -= step;
                _clock += step;
                AdvanceRuns(context, step);
                TickFields(context, damage, step);
            }
        }

        private void AdvanceRuns(CombatContext context, float step)
        {
            for(int i = _runList.Count - 1; i >= 0; --i)
            {
                var run = _runList[i];
                var remaining = step;
                while (remaining > 0f && run.Action != null)
                {
                    var length = run.Action.Length;
                    var to = run.Elapsed + remaining;
                    var clamped = to > length ? length : to;
                    EmitWindow(context, run, run.Elapsed, clamped);
                    remaining -= clamped - run.Elapsed;
                    run.Elapsed = clamped;

                    if (run.Elapsed < length)
                    {
                        break;
                    }
                    if (Finish(context, run) == false)
                    {
                        break;
                    }
                }

                if (run.Action == null)
                {
                    _idleRunStack.Push(run);
                    _runList.RemoveAt(i);
                }
            }
        }

        private bool Finish(CombatContext context, Run run)
        {
            if (run.Action.Loop)
            {
                run.Elapsed = 0f;
                return true;
            }

            var transition = run.Entry.Transition(run.Action.Name);
            if (transition != null && transition.BranchList != null)
            {
                for(int i = 0; i < transition.BranchList.Count; ++i)
                {
                    var b = transition.BranchList[i];
                    if (Passes(context, run, b.Condition) == false)
                    {
                        continue;
                    }
                    var next = run.Entry.Action(b.Dst);
                    if (next == null)
                    {
                        break;
                    }
                    run.Action = next;
                    run.Elapsed = 0f;
                    return next.Length > 0f;
                }
            }

            run.Action = null;
            return false;
        }

        private bool Passes(CombatContext context, Run run, string condition)
        {
            if (string.IsNullOrEmpty(condition))
            {
                return true;
            }
            Condition.CombatConditionScope.Set(context, run.Level, run.Request.X, run.Request.Y);
            var result = Condition.ConditionEvaluator.IsTrue(condition);
            Condition.CombatConditionScope.Clear();
            return result;
        }

        private void EmitWindow(CombatContext context, Run run, float from, float to)
        {
            if (context.Over)
            {
                return;
            }
            EmitNodes(context, run, run.Action.NodeList, from, to);
        }

        private void EmitNodes(CombatContext context, Run run, List<WeaponScriptNode> nodes, float from, float to)
        {
            for(int i = 0; nodes != null && i < nodes.Count; ++i)
            {
                var node = nodes[i];
                if (node.Time < from || node.Time >= to)
                {
                    continue;
                }

                if (node.Kind == "If")
                {
                    for(int j = 0; node.BranchList != null && j < node.BranchList.Count; ++j)
                    {
                        var b = node.BranchList[j];
                        if (Passes(context, run, b.Condition) == false)
                        {
                            continue;
                        }
                        EmitNodes(context, run, b.NodeList, from, to);
                        break;
                    }
                    continue;
                }

                if (node.Kind == "Move")
                {
                    ApplyMoveOverride(run, node);
                    continue;
                }

                if (node.Kind != "Fire")
                {
                    Log.Error("[WeaponMethodScript] 런타임이 모르는 노드다: " + node.Kind);
                    continue;
                }

                FireNode(context, run, node);
            }
        }

        private void ApplyMoveOverride(Run run, WeaponScriptNode node)
        {
            if (node.KeyParamDict == null || node.KeyParamDict.Count == 0)
            {
                return;
            }
            run.KeyMoveOverrideDict = node.KeyParamDict;
            run.KeyStageNextDict = node.KeyStageNextDict;
            run.StageKeepHeading = node.StageKeepHeading;
        }

        private void FireNode(CombatContext context, Run run, WeaponScriptNode node)
        {
            var m = FromArgs(node.KeyArgDict);
            if (m.Move.Speed == 0f && run.KeyMoveOverrideDict == null)
            {
                m.Move.Speed = 1900f;
            }
            if (run.KeyMoveOverrideDict != null)
            {
                MoveMotionBuilder.Overlay(ref m.Move, run.KeyMoveOverrideDict);
            }
            _keyStageNextDict = run.KeyStageNextDict;
            _stageKeepHeading = run.StageKeepHeading;
            if (run.KeyStageNextDict != null)
            {
                m.Move.StageKeepHeading = run.StageKeepHeading;
            }

            if (string.IsNullOrEmpty(m.Handler) == false)
            {
                WeaponMethods.FireMethod(context, run.Damage, "Weapon/Method/" + m.Handler,
                    VisualPathOf(m.VisualName), run.Request);
                return;
            }

            var req = run.Request;
            req.VisualPath = VisualPathOf(m.VisualName);
            req.Dmg = m.Damage.Apply(req.Dmg);
            FireResolved(context, run.Damage, m, req);
        }

        private static string VisualPathOf(string name)
        {
            return string.IsNullOrEmpty(name) ? "Weapon/Visual/Shot" : "Weapon/Visual/" + name;
        }

        private void FireResolved(CombatContext context, DamageSystem damage, Method m, WeaponFireRequest req)
        {
            var visualPath = req.VisualPath;
            var shotIndex = m.SpreadGrowPerShot != 0f || m.AngleStepPerShot != 0f
                ? NextShotCount(m.VisualName ?? "shot")
                : 0;

            var speed = m.SpeedModify.Apply(req.Speed > 0f ? req.Speed : m.Speed);
            var radius = m.SizeModify.Apply(req.Radius > 0f ? req.Radius : VisualRadius(visualPath));
            var count = (int)Math.Round(m.ShotCountModify.Apply(
                m.ShotCount > 0 ? m.ShotCount : Math.Max(1, req.Count)));
            count = Math.Max(1, count);
            m.LifeSeconds = m.LifeModify.Apply(m.LifeSeconds);
            var spread = m.SpreadAngle + m.SpreadGrowPerShot * shotIndex;

            var angle = req.Angle + m.AimOffsetAngle;
            if (m.AngleStepPerShot != 0f)
            {
                angle += m.AngleStepPerShot * shotIndex;
            }
            if (m.AimMode != MethodAimType.Fixed)
            {
                angle = Aim(context, m, req, angle);
            }
            if (m.SweepSpeed != 0f)
            {
                angle = WeaponCalculator.SweepAngle(angle, _clock, m.SweepAngleValue, m.SweepSpeed);
            }

            if (m.EmitKind != MethodEmitType.Bullet)
            {
                EmitJudgeBody(context, damage, m, req, visualPath, angle, spread, count);
                return;
            }

            var formation = m.FormationList;
            if (formation != null && formation.Count > 0)
            {
                var fx = (float)Math.Cos(angle);
                var fy = (float)Math.Sin(angle);
                for(int i = 0; i < formation.Count; ++i)
                {
                    var ox = fx * formation[i].ForwardOffset - fy * formation[i].LateralOffset;
                    var oy = fy * formation[i].ForwardOffset + fx * formation[i].LateralOffset;
                    Shot(context, m, req, angle, angle, req.X + ox, req.Y + oy, speed, radius, i * m.BarrelPhaseStep);
                }
                return;
            }

            if (m.BarrelGap <= 0f && m.AimLineLength > 0f)
            {
                CombatFx.AddBeamRay(context, req.X, req.Y, angle, m.AimLineLength,
                    2f, 0.08f, 255, 77, 94, BeamVariantType.Laser);
            }

            WeaponFireLayout.Build(LayoutOf(m, req, angle, spread, count), _slotList);
            for(int i = 0; i < _slotList.Count; ++i)
            {
                var slot = _slotList[i];
                Shot(context, m, req, slot.Angle, angle, slot.X, slot.Y, speed, radius, slot.LanePhase);
            }
        }

        private static FireLayoutInput LayoutOf(Method m, WeaponFireRequest req, float angle, float spread, int count)
        {
            var input = new FireLayoutInput();
            input.X = req.X;
            input.Y = req.Y;
            input.Angle = angle;
            input.Count = count;
            input.SpreadAngle = spread;
            input.BarrelPairs = m.BarrelPairs > 0 ? m.BarrelPairs : Math.Max(1, req.Count);
            input.BarrelGap = m.BarrelGap;
            input.BarrelStep = m.BarrelStep;
            input.BarrelPhaseStep = m.BarrelPhaseStep;
            input.OriginMode = m.OriginMode;
            input.OriginSpread = m.OriginSpread;
            input.OriginInset = m.OriginInset;
            input.OriginConvergeDistance = m.OriginConvergeDistance;
            return input;
        }

        private void Shot(CombatContext context, Method m, WeaponFireRequest req,
            float angle, float baseAngle, float x, float y, float speed, float radius, float lanePhase)
        {
            var spring = m.Move.SpringOmega != 0f;
            var travelAngle = spring ? baseAngle : angle;
            var lateralSpeed = m.Move.SpringLateralSpeed != 0f || spring == false
                ? m.Move.SpringLateralSpeed
                : (speed > 0f ? speed : m.Move.Speed) * (float)Math.Sin(angle - baseAngle);

            if (m.JitterSpeedFraction != 0f)
            {
                speed *= 1f + (float)RandomUtil.Range(-(double)m.JitterSpeedFraction, m.JitterSpeedFraction);
            }
            if (m.JitterAngleSpan != 0f)
            {
                var half = m.JitterAngleSpan * 0.5f;
                travelAngle += (float)RandomUtil.Range(-(double)half, half);
            }

            var shot = DeployWeapons.AddAllyShot(context, x, y, travelAngle, speed, req.Dmg, m.LifeSeconds, radius,
                req.Source, req.PierceCount, req.Explosive, req.Side, req.Drone,
                0f, 0f, 0f, req.CritChance, req.CritMultiplier, 0f);

            shot.Parametric = true;
            shot.OriginX = x;
            shot.OriginY = y;
            shot.Age = 0f;
            shot.BaseRadius = radius;
            shot.Motion = m.Move;

            ApplyHomingMode(shot);

            if (_keyStageNextDict != null)
            {
                var next = shot.Motion;
                MoveMotionBuilder.Overlay(ref next, _keyStageNextDict);
                next.StageAtSeconds = 0f;
                next.StageAtDistance = 0f;
                shot.StageNextMotion = next;
                shot.HasStageNextMotion = true;
                shot.Motion.StageKeepHeading = _stageKeepHeading;
            }

            var visual = GameRoot.Instance.WeaponVisualDataContainer.Get(req.VisualPath);
            if (visual != null)
            {
                shot.TrailRibbonLength = visual.TrailRibbonLength;
                shot.TrailRibbonWidth = visual.TrailRibbonWidth;
                ColorHelper.ToRgb(visual.TrailHeadColor, out shot.TrailHeadR, out shot.TrailHeadG, out shot.TrailHeadB);
            }
            shot.Motion.SpringLateralSpeed = lateralSpeed;
            shot.Motion.SinePhase = m.Move.SinePhase + lanePhase;
            shot.NoiseSeed = ++_noiseSeed;

            if (req.Depth < WeaponMethods.MaxPatternDepth)
            {
                shot.DeathPatternPath = m.OnDeathWeaponCode;
                shot.CarryPatternPath = m.CarryWeaponCode;
                shot.CarryInterval = m.CarryInterval;
                shot.PatternDepth = req.Depth;
                shot.StageNextMotionPath = m.StageNextMethodPath;
                shot.StageSpawnPatternPath = m.StageSpawnCode;
            }

            CombatManager.AdvanceParametric(shot, 0f);
        }

        private float Aim(CombatContext context, Method m, WeaponFireRequest req, float angle)
        {
            var range = m.AimRange > 0f ? m.AimRange : float.MaxValue;
            var bestDistanceSquared = range * range;
            Enemy best = null;
            for(int i = 0; i < context.EnemyList.Count; ++i)
            {
                var e = context.EnemyList[i];
                if (e.Dead)
                {
                    continue;
                }
                var dx = e.X - req.X;
                var dy = e.Y - req.Y;
                var d2 = dx * dx + dy * dy;
                if (d2 < bestDistanceSquared)
                {
                    bestDistanceSquared = d2;
                    best = e;
                }
            }
            if (best == null)
            {
                return angle;
            }

            var vx = best.StreamVx;
            var vy = best.StreamVy;
            if (vx == 0f && vy == 0f)
            {
                vy = best.Speed;
            }
            var lead = m.AimMode == MethodAimType.Predict ? m.AimLeadSeconds : 0f;
            return WeaponFireLayout.AimAngle(req.X, req.Y, best.X, best.Y, vx, vy, lead);
        }

        private int NextShotCount(string methodPath)
        {
            _keyShotCountDict.TryGetValue(methodPath, out var n);
            _keyShotCountDict[methodPath] = n + 1;
            return n;
        }

        public bool ApplyStage(Projectile shot)
        {
            var endParent = shot.Motion.StageEndParent;

            if (shot.HasStageNextMotion)
            {
                if (shot.Motion.StageKeepHeading)
                {
                    shot.BaseAngle = (float)Math.Atan2(shot.Vy, shot.Vx);
                }
                shot.OriginX = shot.X;
                shot.OriginY = shot.Y;
                shot.Age = 0f;
                shot.Motion = shot.StageNextMotion;
                shot.HasStageNextMotion = false;
                ApplyHomingMode(shot);
                CombatManager.AdvanceParametric(shot, 0f);
                return endParent;
            }

            if (shot.Motion.StageEndParent)
            {
                return true;
            }
            shot.Motion.StageAtSeconds = 0f;
            shot.Motion.StageAtDistance = 0f;
            return false;
        }

        private static void ApplyHomingMode(Projectile shot)
        {
            if (shot.Motion.HomingTurnRate == 0f)
            {
                return;
            }
            shot.Parametric = false;
            shot.Speed = shot.Motion.Speed;
            shot.Accel = shot.Motion.Acceleration;
            shot.Vx = (float)Math.Cos(shot.BaseAngle) * shot.Speed;
            shot.Vy = (float)Math.Sin(shot.BaseAngle) * shot.Speed;
        }

        private void EmitJudgeBody(CombatContext context, DamageSystem damage, Method m, WeaponFireRequest req,
            string visualPath, float angle, float spread, int count)
        {
            var n = Math.Max(1, count);
            for(int i = 0; i < n; ++i)
            {
                var a = spread > 0f && n > 1 ? WeaponCalculator.FanAngle(angle, i, n, spread) : angle;
                var f = context.Pools.MethodFields.Get();
                f.VisualPath = visualPath;
                f.X = req.X;
                f.Y = req.Y;
                f.BaseX = req.X;
                f.BaseY = req.Y;
                f.Age = 0f;
                f.NoiseAmplitude = m.EmitNoiseAmplitude;
                f.NoiseFrequency = m.EmitNoiseFrequency;
                f.NoiseSeed = ++_noiseSeed;
                f.Angle = a;
                f.BaseAngle = a;
                f.SweepArc = m.SweepAngleValue;
                f.SweepSpeed = m.SweepSpeed;
                f.Dmg = req.Dmg;
                f.Source = req.Source;
                f.HitSet = context.Pools.GetHitSet();
                f.Kind = m.EmitKind;
                f.Life = m.EmitDuration;
                f.Traveled = 0f;
                f.Speed = 0f;

                switch (m.EmitKind)
                {
                    case MethodEmitType.Beam:
                        f.Width = m.EmitWidth;
                        f.MaxDistance = m.EmitLength;
                        break;
                    case MethodEmitType.Ring:
                        f.Width = m.EmitWidth;
                        f.MaxDistance = m.EmitLength;
                        f.Speed = m.EmitGrowSpeed;
                        break;
                    case MethodEmitType.Field:
                        f.Radius = m.EmitLength;
                        f.PulseInterval = m.EmitWidth > 0f ? m.EmitWidth : 0.25f;
                        f.PulseTimer = 0f;
                        break;
                    default:
                        f.Width = m.EmitAngle;
                        f.MaxDistance = m.EmitLength;
                        break;
                }
                _fieldList.Add(f);
                TickField(context, damage, f, 0f);
            }
        }

        private void TickFields(CombatContext context, DamageSystem damage, float step)
        {
            for(int i = _fieldList.Count - 1; i >= 0; --i)
            {
                var f = _fieldList[i];
                f.Life -= step;
                TickField(context, damage, f, step);
                if (f.Life <= 0f)
                {
                    context.Pools.Release(f);
                    _fieldList.RemoveAt(i);
                }
            }
        }

        private void TickField(CombatContext context, DamageSystem damage, MethodField f, float step)
        {
            if (context.Over)
            {
                return;
            }
            if (f.SweepSpeed != 0f)
            {
                f.Angle = WeaponCalculator.SweepAngle(f.BaseAngle, f.Age, f.SweepArc, f.SweepSpeed);
            }

            f.Age += step;
            if (f.NoiseAmplitude > 0f && f.NoiseFrequency > 0f)
            {
                var wobble = f.NoiseAmplitude * Utility.ValueNoise.Sample(f.NoiseSeed, f.NoiseFrequency * f.Age);
                f.X = f.BaseX - (float)Math.Sin(f.Angle) * wobble;
                f.Y = f.BaseY + (float)Math.Cos(f.Angle) * wobble;
            }

            var dx = (float)Math.Cos(f.Angle);
            var dy = (float)Math.Sin(f.Angle);

            if (f.Kind == MethodEmitType.Ring)
            {
                f.Traveled += f.Speed * step;
                if (f.Traveled > f.MaxDistance)
                {
                    f.Traveled = f.MaxDistance;
                }
            }
            else if (f.Kind == MethodEmitType.Field)
            {
                f.PulseTimer -= step;
                if (f.PulseTimer > 0f)
                {
                    return;
                }
                f.PulseTimer = f.PulseInterval;
                f.HitSet.Clear();
            }

            for(int j = context.EnemyList.Count - 1; j >= 0; --j)
            {
                if (j >= context.EnemyList.Count)
                {
                    continue;
                }
                var e = context.EnemyList[j];
                if (CombatCollision.Hittable(e) == false || f.HitSet.Contains(e.Id))
                {
                    continue;
                }
                bool hit;

                switch (f.Kind)
                {
                    case MethodEmitType.Beam:
                        hit = CombatCollision.Band(f.X, f.Y, dx, dy, f.MaxDistance, f.Width, e.X, e.Y, e.R);
                        break;
                    case MethodEmitType.Ring:
                        hit = CombatCollision.Ring(f.X, f.Y, f.Traveled, f.Width, e.X, e.Y, e.R);
                        break;
                    case MethodEmitType.Field:
                        hit = CombatCollision.Circle(f.X, f.Y, f.Radius, e.X, e.Y, e.R);
                        break;
                    default:
                        hit = CombatCollision.Fan(f.X, f.Y, Math.Atan2(dy, dx), f.Width, f.MaxDistance, e.X, e.Y, e.R);
                        break;
                }

                if (hit == false)
                {
                    continue;
                }
                f.HitSet.Add(e.Id);
                if (damage != null)
                {
                    CombatHit.DealTo(context, damage, e, f.Dmg, f.Source);
                }
            }
        }

        private float VisualRadius(string visualPath)
        {
            if (string.IsNullOrEmpty(visualPath))
            {
                return 0f;
            }
            var visual = GameRoot.Instance.WeaponVisualDataContainer.Get(visualPath);
            return visual != null ? visual.HitRadius : 0f;
        }

        private struct Modify
        {
            public bool HasChange;
            public float Change;
            public float ChangeMax;
            public bool HasFix;
            public float Fix;
            public float FixMax;
            public bool ChangeIsRange;
            public bool FixIsRange;

            public float Apply(float value)
            {
                if (HasFix)
                {
                    return FixIsRange ? (float)RandomUtil.Range(Fix, FixMax) : Fix;
                }
                if (HasChange == false)
                {
                    return value;
                }
                var percent = ChangeIsRange ? (float)RandomUtil.Range(Change, ChangeMax) : Change;
                return value * (1f + percent * 0.01f);
            }
        }

        private static void TakeModify(ref Modify modify, string suffix, object value)
        {
            switch (suffix)
            {
                case "Change":
                    modify.HasChange = true;
                    modify.Change = Number(value);
                    break;
                case "ChangeMax":
                    modify.ChangeIsRange = true;
                    modify.ChangeMax = Number(value);
                    break;
                case "Fix":
                    modify.HasFix = true;
                    modify.Fix = Number(value);
                    break;
                case "FixMax":
                    modify.FixIsRange = true;
                    modify.FixMax = Number(value);
                    break;
            }
        }

        private static bool TakeModifyArg(ref Method m, string key, object value)
        {
            string prefix = null;
            if (key.StartsWith("Change"))
            {
                prefix = key.EndsWith("Max") ? "ChangeMax" : "Change";
            }
            else if (key.StartsWith("Fix"))
            {
                prefix = key.EndsWith("Max") ? "FixMax" : "Fix";
            }
            if (prefix == null)
            {
                return false;
            }
            var head = key.StartsWith("Change") ? "Change".Length : "Fix".Length;
            var tail = key.EndsWith("Max") ? key.Length - head - 3 : key.Length - head;
            if (tail <= 0)
            {
                return false;
            }
            var target = key.Substring(head, tail);

            switch (target)
            {
                case "Damage": TakeModify(ref m.Damage, prefix, value); return true;
                case "Count": TakeModify(ref m.ShotCountModify, prefix, value); return true;
                case "Speed": TakeModify(ref m.SpeedModify, prefix, value); return true;
                case "Size": TakeModify(ref m.SizeModify, prefix, value); return true;
                case "Life": TakeModify(ref m.LifeModify, prefix, value); return true;
            }
            return false;
        }

        private Method FromArgs(Dictionary<string, object> args)
        {
            var m = new Method();
            m.Valid = true;
            m.ShotCount = 1;
            m.OriginMode = MethodOriginType.Muzzle;
            m.AimMode = MethodAimType.Fixed;
            m.EmitKind = MethodEmitType.Bullet;
            m.LifeSeconds = 1.2f;

            if (args == null)
            {
                return m;
            }

            foreach (var pair in args)
            {
                var key = pair.Key;
                var value = pair.Value;
                if (TakeModifyArg(ref m, key, value))
                {
                    continue;
                }
                switch (key)
                {
                    case "Visual": m.VisualName = Text(value); break;
                    case "Weapon": m.ChildWeapon = Text(value); break;
                    case "Handler": m.Handler = Text(value); break;

                    case "ShotCount": m.ShotCount = (int)Number(value); break;
                    case "SpreadAngle": m.SpreadAngle = Number(value); break;
                    case "SpreadGrowPerShot": m.SpreadGrowPerShot = Number(value); break;
                    case "AimOffsetAngle": m.AimOffsetAngle = Number(value); break;
                    case "AngleStepPerShot": m.AngleStepPerShot = Number(value); break;
                    case "SweepAngle": m.SweepAngleValue = Number(value); break;
                    case "SweepSpeed": m.SweepSpeed = Number(value); break;
                    case "BarrelPairs": m.BarrelPairs = (int)Number(value); break;
                    case "BarrelGap": m.BarrelGap = Number(value); break;
                    case "BarrelStep": m.BarrelStep = Number(value); break;
                    case "BarrelPhaseStep": m.BarrelPhaseStep = Number(value); break;
                    case "OriginSpread": m.OriginSpread = Number(value); break;
                    case "OriginInset": m.OriginInset = Number(value); break;
                    case "OriginConvergeDistance": m.OriginConvergeDistance = Number(value); break;
                    case "AimLeadSeconds": m.AimLeadSeconds = Number(value); break;
                    case "AimRange": m.AimRange = Number(value); break;
                    case "AimLineLength": m.AimLineLength = Number(value); break;
                    case "EmitWidth": m.EmitWidth = Number(value); break;
                    case "EmitAngle": m.EmitAngle = Number(value); break;
                    case "EmitLength": m.EmitLength = Number(value); break;
                    case "EmitDuration": m.EmitDuration = Number(value); break;
                    case "EmitGrowSpeed": m.EmitGrowSpeed = Number(value); break;
                    case "EmitNoiseAmplitude": m.EmitNoiseAmplitude = Number(value); break;
                    case "EmitNoiseFrequency": m.EmitNoiseFrequency = Number(value); break;
                    case "LifeSeconds": m.LifeSeconds = Number(value); break;
                    case "OnDeathWeaponCode": m.OnDeathWeaponCode = Text(value); break;
                    case "CarryWeaponCode": m.CarryWeaponCode = Text(value); break;
                    case "CarryInterval": m.CarryInterval = Number(value); break;

                    case "OriginMode": m.OriginMode = ToEnum<MethodOriginType>(value); break;
                    case "AimMode": m.AimMode = ToEnum<MethodAimType>(value); break;
                    case "EmitKind": m.EmitKind = ToEnum<MethodEmitType>(value); break;

                    default:
                        Log.Error("[WeaponMethodScript] 런타임이 모르는 발사 인자다: " + key);
                        break;
                }
            }
            return m;
        }

        private static float Number(object v)
        {
            return v == null ? 0f : Convert.ToSingle(v);
        }

        private static string Text(object v)
        {
            return v == null ? null : v.ToString();
        }

        private static T ToEnum<T>(object v) where T : struct
        {
            T parsed;
            return global::System.Enum.TryParse(Text(v), true, out parsed) ? parsed : default(T);
        }

    }
}
