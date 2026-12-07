using System;
using Game.Core;
using System.Collections.Generic;

namespace Game.Combat
{
    public class WeaponMethodCone : IWeaponMethod, IWeaponMethodRenderSource
    {
        private const float SwayFollow = 8f;

        private const float FieldReach = 0.75f;

        private const float RootReach = 0.4f;

        private const float EdgeFraction = 0.66f;

        private struct Preset
        {
            public float Range;
            public float Arc;
            public float Duration;
            public float BurnDuration;
            public float BurnFraction;
            public float IntroSeconds;
            public float OutroSeconds;
            public float FlickerAmount;
            public float FlickerSpeed;
            public float StartOffset;
        }

        private struct Live
        {
            public float Remain;
            public float Dps;
            public string Source;
        }

        private class SkillCone
        {
            public SkillShot Shot;
            public float Range;
            public float Length;
            public float Arc;
            public float Facing;
            public float Offset;
            public float Remain;
            public float Dmg;
            public bool Once;
            public bool Endless;
            public HashSet<int> HitSet;
            public SkillFan Fan;
            public CombatSkillModule Sway;
            public string VisualPath;
            public string MethodPath;
            public float Age;
            public float Total;
            public float Sweep;
            public int EdgeBurn;
            public Dictionary<int, float> IdEdgeAtDict;
        }

        private Dictionary<string, Preset> _keyParamDict = new Dictionary<string, Preset>(4);
        private Dictionary<string, Live> _keyActiveDict = new Dictionary<string, Live>(4);
        private List<string> _keyList = new List<string>(4);
        private List<SkillCone> _coneList = new List<SkillCone>(4);


        void IWeaponMethod.Setup(CombatContext context)
        {
            _keyParamDict.Clear();
            _keyActiveDict.Clear();
            _coneList.Clear();
        }

        void IWeaponMethod.Fire(CombatContext context, DamageSystem damage, WeaponFireRequest req)
        {
            var p = Params(req.MethodPath);
            if (req.Skill != null)
            {
                FireSkill(context, req, p);
                return;
            }
            var key = req.MethodPath;

            Live live;
            live.Remain = req.Duration > 0f ? req.Duration : p.Duration;
            live.Dps = req.Dmg;
            live.Source = req.Source;
            _keyActiveDict[key] = live;
        }

        private const float SameOffset = 0.01f;

        private void FireSkill(CombatContext context, WeaponFireRequest req, Preset p)
        {
            var endless = req.Duration >= float.MaxValue;
            var offset = req.Angle - SkillTargets.Forward;
            var size = req.SizeScale > 0f ? req.SizeScale : 1f;
            if (endless)
            {
                for(int i = _coneList.Count - 1; i >= 0; --i)
                {
                    if (_coneList[i].Endless && _coneList[i].Shot.Skill == req.Skill
                        && WeaponCalculator.AngleDelta(_coneList[i].Offset, offset) < SameOffset)
                    {
                        _coneList[i].Fan.Removed = true;
                        _coneList.RemoveAt(i);
                    }
                }
            }
            var cone = new SkillCone
            {
                Shot = SkillTriggers.Begin(req),
                Range = (req.Range > 0f ? req.Range : p.Range) * size,
                Arc = (req.Arc > 0f ? req.Arc : p.Arc) * size,
                Facing = req.Angle,
                Offset = offset,
                Remain = req.Duration > 0f ? req.Duration : p.Duration,
                Dmg = req.Dmg,
                Once = req.Once,
                Endless = endless,
                HitSet = req.Once ? new HashSet<int>() : null,
                Sway = req.Skill.Module(SkillTriggerType.Fire, SkillModuleType.Sway),
                VisualPath = req.VisualPath,
                MethodPath = req.MethodPath,
            };
            cone.Length = cone.Range;
            cone.Total = cone.Remain;
            cone.Sweep = endless ? 0f : req.Skill.Branch.Get(AugmentValueType.SweepArc);
            cone.EdgeBurn = (int)req.Skill.Branch.Get(AugmentValueType.Amount);
            if (cone.EdgeBurn > 0)
            {
                cone.IdEdgeAtDict = new Dictionary<int, float>(8);
            }
            if (cone.Sway != null)
            {
                cone.Arc = cone.Sway.Values.Get(AugmentValueType.MinimumArc);
            }
            cone.Fan = new SkillFan
            {
                X = req.X,
                Y = req.Y,
                Facing = cone.Facing,
                Length = cone.Length,
                Arc = cone.Arc,
                Life = cone.Remain,
                MaxLife = cone.Once ? cone.Remain : 1f,
                ColorType = req.Skill.ColorType,
                Drawn = WeaponVisualResolver.TryGetSprite(req.VisualPath, out _) || SkillEffects.Has(req.VisualPath),
            };
            context.Augment.Skills.FanList.Add(cone.Fan);
            _coneList.Add(cone);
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
                live.Remain -= dt;
                if (live.Remain <= 0f)
                {
                    _keyActiveDict.Remove(key);
                }
                else
                {
                    _keyActiveDict[key] = live;
                }
                if (context.Over)
                {
                    continue;
                }

                var p = Params(key);
                for(int i = context.EnemyList.Count - 1; i >= 0; --i)
                {
                    if (i >= context.EnemyList.Count)
                    {
                        continue;
                    }
                    var e = context.EnemyList[i];
                    if (CombatCollision.Hittable(e) == false
                        || CombatCollision.Fan(pl.X, pl.Y, pl.Angle, p.Arc, p.Range, e.X, e.Y, e.R) == false)
                    {
                        continue;
                    }

                    if (p.BurnFraction > 0f)
                    {
                        SkillStatus.Burn(context, e, live.Source);
                    }
                    CombatHit.DealOverTime(context, damage, e, live.Dps * dt, live.Source);
                }
            }
        }

        private void TickSkill(CombatContext context, DamageSystem damage, float dt)
        {
            var pl = context.PlayerState;
            for(int i = _coneList.Count - 1; i >= 0; --i)
            {
                var cone = _coneList[i];
                var skill = cone.Shot.Skill;
                cone.Age += dt;
                if (cone.Endless == false)
                {
                    cone.Remain -= dt;
                }
                var gone = cone.Remain <= 0f || context.Over
                    || (cone.Endless && context.Augment.Skills.List.Contains(skill) == false);
                if (gone)
                {
                    cone.Fan.Removed = true;
                    _coneList.RemoveAt(i);
                    continue;
                }

                if (cone.Sway != null)
                {
                    Bend(context, cone, dt);
                }
                else
                {
                    cone.Facing = SkillTargets.Forward + cone.Offset;
                    if (cone.Sweep > 0f && cone.Total > 0f)
                    {
                        cone.Facing += cone.Sweep * (Math.Min(1f, cone.Age / cone.Total) - 0.5f);
                    }
                }

                var half = cone.Arc * 0.5f;
                var enemies = context.EnemyList;
                for(int j = enemies.Count - 1; j >= 0; --j)
                {
                    if (j >= enemies.Count)
                    {
                        continue;
                    }
                    var e = enemies[j];
                    if (CombatCollision.Hittable(e) == false
                        || CombatCollision.Fan(pl.X, pl.Y, cone.Facing, half, cone.Length, e.X, e.Y, e.R) == false)
                    {
                        continue;
                    }
                    var dx = e.X - pl.X;
                    var dy = e.Y - pl.Y;
                    var near = SkillTriggers.Proximity(cone.Shot, (float)Math.Sqrt(dx * dx + dy * dy), cone.Length);
                    if (cone.EdgeBurn > 0)
                    {
                        Edge(context, cone, e, (float)Math.Atan2(dy, dx), half);
                    }
                    if (cone.Once)
                    {
                        if (cone.HitSet.Add(e.Id))
                        {
                            SkillTriggers.Hit(context, damage, cone.Shot, e, cone.Dmg * near, cone.Facing);
                        }
                        continue;
                    }
                    SkillTriggers.Hit(context, damage, cone.Shot, e, cone.Dmg * near * dt, cone.Facing, true);
                }
                SkillTriggers.TouchFan(context, damage, cone.Shot, pl.X, pl.Y, cone.Facing, half, cone.Length);
                SkillFields.Trail(context, cone.Shot, pl.X + (float)Math.Cos(cone.Facing) * cone.Length * FieldReach,
                    pl.Y + (float)Math.Sin(cone.Facing) * cone.Length * FieldReach);

                var fan = cone.Fan;
                fan.X = pl.X;
                fan.Y = pl.Y;
                fan.Facing = cone.Facing;
                fan.Length = cone.Length;
                fan.Arc = cone.Arc;
                fan.Life = cone.Once ? cone.Remain : 1f;
            }
        }

        void IWeaponMethodRenderSource.Collect(List<MethodRenderItem> output)
        {
            for(int i = 0; i < _coneList.Count; ++i)
            {
                var cone = _coneList[i];
                if (cone.Fan.Drawn == false)
                {
                    continue;
                }
                var p = Params(cone.MethodPath);
                var grow = p.IntroSeconds > 0f ? Math.Min(1f, cone.Age / p.IntroSeconds) : 1f;
                if (cone.Endless == false)
                {
                    var outro = Math.Max(p.OutroSeconds, cone.Total - p.IntroSeconds);
                    if (outro > 0f)
                    {
                        grow = Math.Min(grow, cone.Remain / outro);
                    }
                }
                grow = 1f - (1f - grow) * (1f - grow);
                var mouthX = cone.Fan.X + (float)Math.Cos(cone.Facing) * p.StartOffset;
                var mouthY = cone.Fan.Y + (float)Math.Sin(cone.Facing) * p.StartOffset;
                if (SkillEffects.Track(output, cone, 0, cone.Shot, cone.VisualPath, mouthX, mouthY, cone.Facing,
                        cone.Length * (float)Math.Tan(cone.Arc * 0.5f), cone.Length - p.StartOffset, grow))
                {
                    var tracked = output[output.Count - 1];
                    tracked.Ground = true;
                    output[output.Count - 1] = tracked;
                    continue;
                }
                var flicker = 1f + (float)Math.Sin(cone.Age * p.FlickerSpeed) * p.FlickerAmount;
                var length = (cone.Length - p.StartOffset) * grow * flicker;
                if (length <= 0f)
                {
                    continue;
                }
                var width = 2f * cone.Length * grow * (float)Math.Tan(cone.Arc * 0.5f) * (2f - flicker);
                var reach = p.StartOffset + length * 0.5f;
                var item = new MethodRenderItem();
                item.X = cone.Fan.X + (float)Math.Cos(cone.Facing) * reach;
                item.Y = cone.Fan.Y + (float)Math.Sin(cone.Facing) * reach;
                item.Angle = cone.Facing;
                item.VisualPath = cone.VisualPath;
                item.Width = width;
                item.Height = length;
                output.Add(item);
            }
        }

        private static void Edge(CombatContext context, SkillCone cone, Enemy e, float angle, float half)
        {
            var off = Math.Abs(WeaponCalculator.AngleDelta(cone.Facing, angle));
            if (off < half * EdgeFraction)
            {
                return;
            }
            var tick = GameRoot.Instance.SkillConfigDataContainer.Data.EffectTickSeconds;
            if (cone.IdEdgeAtDict.TryGetValue(e.Id, out var at) && context.Time - at < tick)
            {
                return;
            }
            cone.IdEdgeAtDict[e.Id] = context.Time;
            SkillStatus.StackBurn(context, e, cone.EdgeBurn, cone.Shot.Source, cone.Shot.Skill.Effect.BurnScale);
        }

        private static void Bend(CombatContext context, SkillCone cone, float dt)
        {
            var p = context.PlayerState;
            var v = cone.Sway.Values;
            var max = v.Get(AugmentValueType.Arc);
            var min = v.Get(AugmentValueType.MinimumArc);
            var moveSpeed = (float)Math.Max(1.0, context.Stats.MoveSpeed);
            var sway = Math.Max(-1f, Math.Min(1f, p.Vx / moveSpeed));
            var k = Math.Min(1f, dt * SwayFollow);
            var targetArc = min + (max - min) * Math.Abs(sway);
            var targetFacing = SkillTargets.Forward - sway * (max - min) * 0.5f;
            var targetLength = cone.Range * (1f + v.Get(AugmentValueType.GrowthRatio) * (1f - Math.Abs(sway)));
            cone.Arc += (targetArc - cone.Arc) * k;
            cone.Facing += (targetFacing - cone.Facing) * k;
            cone.Length += (targetLength - cone.Length) * k;
        }

        private Preset Params(string methodPath)
        {
            var key = methodPath ?? string.Empty;
            if (_keyParamDict.TryGetValue(key, out var p))
            {
                return p;
            }

            var data = GameRoot.Instance.WeaponMethodConeDataContainer.Get(key);
            p.Range = data.Range;
            p.Arc = data.Arc;
            p.Duration = data.DurationSeconds;
            p.BurnDuration = data.BurnSeconds;
            p.BurnFraction = data.BurnFraction;
            p.IntroSeconds = data.IntroSeconds;
            p.OutroSeconds = data.OutroSeconds;
            p.FlickerAmount = data.FlickerAmount;
            p.FlickerSpeed = data.FlickerSpeed;
            p.StartOffset = data.StartOffset;

            _keyParamDict[key] = p;
            return p;
        }
    }
}
