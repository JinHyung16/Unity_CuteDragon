using Game.Core;
using System.Collections.Generic;

namespace Game.Combat
{
    public class WeaponMethodDrop : IWeaponMethod, IWeaponMethodRenderSource
    {
        private const int SweepPhase = 1;

        private const int RiftPhase = -1;

        private const float RiftTilt = 0.3f;

        private string _source = string.Empty;
        private Dictionary<string, Preset> _keyParamDict = new Dictionary<string, Preset>(4);
        private List<MethodField> _dropList = new List<MethodField>(16);
        private List<Enemy> _pickedList = new List<Enemy>(8);
        private HashSet<int> _excludeSet = new HashSet<int>();

        void IWeaponMethod.Setup(CombatContext context)
        {
            _keyParamDict.Clear();
            for(int i = 0; i < _dropList.Count; ++i)
            {
                context.Pools.Release(_dropList[i]);
            }
            _dropList.Clear();
        }

        void IWeaponMethod.Fire(CombatContext context, DamageSystem damage, WeaponFireRequest req)
        {
            if (context.Over)
            {
                return;
            }

            var p = Params(req.MethodPath);
            var n = req.Count > 0 ? req.Count : p.Count;
            _source = req.Source;

            if (req.Skill != null)
            {
                FireSkill(context, req, p, n);
                return;
            }
            if (context.EnemyList.Count == 0)
            {
                return;
            }

            for(int i = 0; i < n; ++i)
            {
                var randIndex = (int)(context.Rand01() * context.EnemyList.Count) % context.EnemyList.Count;
                var t = context.EnemyList[randIndex];
                if (t == null || t.Dead)
                {
                    continue;
                }

                var d = context.Pools.MethodFields.Get();
                d.MethodPath = req.MethodPath;
                d.VisualPath = req.VisualPath;
                d.X = t.X + (p.Scatter > 0f ? WeaponCalculator.Jitter(context.Rand01(), p.Scatter) : 0f);
                d.Y = t.Y + (p.Scatter > 0f ? WeaponCalculator.Jitter(context.Rand01(), p.Scatter) : 0f);
                d.Radius = p.BlastRadius;
                d.Dmg = req.Dmg;
                d.Life = p.DelayJitter > 0f ? p.Delay + context.Rand01() * p.DelayJitter : p.Delay;
                _dropList.Add(d);
            }
        }

        private void FireSkill(CombatContext context, WeaponFireRequest req, Preset p, int n)
        {
            var radius = req.BlastRadius > 0f ? req.BlastRadius : p.BlastRadius;
            var skill = req.Skill;
            var targetType = req.Via != null ? req.Via.Data.SkillTargetType : skill.Data.SkillTargetType;
            if (targetType == SkillTargetType.All)
            {
                FireSweep(context, req, p, global::System.Math.Max(1, n));
                return;
            }
            if (req.Via != null)
            {
                if (skill.Values.Has(AugmentValueType.Width) && req.Target != null)
                {
                    FireRift(context, req, p, n, req.Target);
                    return;
                }
                FireVia(context, req, p, n, radius, targetType);
                return;
            }
            if (targetType == SkillTargetType.Random || skill.Module(SkillTriggerType.Fire, SkillModuleType.RandomTarget) != null)
            {
                FireScatter(context, req, p, n, radius, false);
                return;
            }
            if (targetType == SkillTargetType.Nearest && skill.Values.Has(AugmentValueType.Width))
            {
                FireRift(context, req, p, n, Alternate(context, req));
                return;
            }
            if (targetType == SkillTargetType.Nearest)
            {
                FireNearest(context, req, p, n, radius, req.X, req.Y, null);
                return;
            }
            if (targetType == SkillTargetType.Strongest)
            {
                FireStrongest(context, req, p, n, radius);
                return;
            }
            if (targetType == SkillTargetType.CrowdRow)
            {
                if (SkillTargets.DensestRow(context, radius, out var rowX, out var rowY) == false)
                {
                    return;
                }
                for(int k = 0; k < n; ++k)
                {
                    var x = rowX + (k - (n - 1) * 0.5f) * p.RowGap;
                    Add(context, req, p, x, rowY, radius, p.Delay + req.Step * k, -1);
                }
                return;
            }

            if (targetType == SkillTargetType.Crowd && skill.Values.Has(AugmentValueType.Width))
            {
                FireRift(context, req, p, n, SkillTargets.Densest(context,
                    global::System.Math.Min(skill.Values.Get(AugmentValueType.Distance), CombatContext.ViewW) * 0.5f, null));
                return;
            }

            _pickedList.Clear();
            for(int k = 0; k < n; ++k)
            {
                var target = SkillTargets.Densest(context, radius, _pickedList);
                if (target == null)
                {
                    break;
                }
                _pickedList.Add(target);
                var locked = Add(context, req, p, target.X, target.Y, radius, p.Delay, target.Id);
                locked.Lock = true;
            }
        }

        private Enemy Alternate(CombatContext context, WeaponFireRequest req)
        {
            var alternate = req.Skill.Module(SkillTriggerType.Fire, SkillModuleType.Alternate);
            if (alternate != null && alternate.Values.Has(AugmentValueType.MaxCount))
            {
                return RandomNear(context, req, alternate);
            }
            var picks = alternate != null ? global::System.Math.Max(1, (int)alternate.Values.Get(AugmentValueType.Count)) : 1;
            var turn = alternate != null ? alternate.Counter++ % picks : 0;
            _excludeSet.Clear();
            Enemy target = null;
            for(int k = 0; k <= turn; ++k)
            {
                var next = SkillTargets.Nearest(context, req.X, req.Y, float.MaxValue, _excludeSet);
                if (next == null)
                {
                    break;
                }
                target = next;
                _excludeSet.Add(next.Id);
            }
            return target;
        }

        private Enemy RandomNear(CombatContext context, WeaponFireRequest req, CombatSkillModule alternate)
        {
            _excludeSet.Clear();
            _pickedList.Clear();
            var pool = global::System.Math.Max(1, (int)alternate.Values.Get(AugmentValueType.MaxCount));
            for(int k = 0; k < pool; ++k)
            {
                var next = SkillTargets.Nearest(context, req.X, req.Y, float.MaxValue, _excludeSet);
                if (next == null)
                {
                    break;
                }
                _excludeSet.Add(next.Id);
                _pickedList.Add(next);
            }
            if (_pickedList.Count > 1)
            {
                for(int k = _pickedList.Count - 1; k >= 0; --k)
                {
                    if (_pickedList[k].Id == alternate.Counter)
                    {
                        _pickedList.RemoveAt(k);
                    }
                }
            }
            if (_pickedList.Count == 0)
            {
                return null;
            }
            var picked = _pickedList[(int)(context.Rand01() * _pickedList.Count) % _pickedList.Count];
            alternate.Counter = picked.Id;
            return picked;
        }

        private void FireRift(CombatContext context, WeaponFireRequest req, Preset p, int n, Enemy target)
        {
            if (target == null)
            {
                return;
            }
            var v = req.Skill.Values;
            var area = v.Or(AugmentValueType.AreaScale, 1f);
            var length = global::System.Math.Min(v.Get(AugmentValueType.Distance) * area, CombatContext.ViewW);
            var width = v.Get(AugmentValueType.Width) * area * (req.SizeScale > 0f ? req.SizeScale : 1f);
            var half = length * 0.5f;
            var cx = 0f;
            var cy = 0f;
            var crowd = 0;
            var enemies = context.EnemyList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                var e = enemies[i];
                if (CombatCollision.Hittable(e) && (e.X - target.X) * (e.X - target.X) + (e.Y - target.Y) * (e.Y - target.Y) <= half * half)
                {
                    cx += e.X;
                    cy += e.Y;
                    crowd++;
                }
            }
            var centerX = crowd > 0 ? cx / crowd : target.X;
            var centerY = crowd > 0 ? cy / crowd : target.Y;
            var shot = SkillTriggers.Begin(req);
            req.Shot = shot;
            shot.RiftLength = length;
            var x = global::System.Math.Max(FieldWorld.ViewX0(context) + half,
                global::System.Math.Min(FieldWorld.ViewX0(context) + CombatContext.ViewW - half, centerX));
            var step = req.Step > 0f ? req.Step : p.Delay;
            for(int k = 0; k < global::System.Math.Max(1, n); ++k)
            {
                var d = Add(context, req, p, x, centerY, width * 0.5f, p.Delay + step * k, -1);
                d.Phase = RiftPhase;
                d.MaxDistance = length;
                d.Angle = k == 0 ? 0f : (k % 2 == 1 ? RiftTilt : -RiftTilt);
            }
        }

        private void Rift(CombatContext context, DamageSystem damage, MethodField d)
        {
            var dx = (float)global::System.Math.Cos(d.Angle);
            var dy = (float)global::System.Math.Sin(d.Angle);
            var half = d.MaxDistance * 0.5f;
            var x0 = d.X - dx * half;
            var y0 = d.Y - dy * half;
            var enemies = context.EnemyList;
            for(int j = enemies.Count - 1; j >= 0; --j)
            {
                if (j >= enemies.Count)
                {
                    continue;
                }
                var e = enemies[j];
                if (CombatCollision.Hittable(e) == false
                    || CombatCollision.Band(x0, y0, dx, dy, d.MaxDistance, d.Radius * 2f, e.X, e.Y, e.R) == false)
                {
                    continue;
                }
                SkillTriggers.Hit(context, damage, d.Shot, e, d.Dmg, d.Angle);
            }
            var count = (int)d.Shot.Skill.Values.Or(AugmentValueType.MaxCount, 1f);
            SkillEffects.Rift(context, d.Shot, d.VisualPath, x0, y0, x0 + dx * d.MaxDistance, y0 + dy * d.MaxDistance,
                d.Radius, count);
        }

        private void FireSweep(CombatContext context, WeaponFireRequest req, Preset p, int n)
        {
            var shot = SkillTriggers.Begin(req);
            req.Shot = shot;
            var x = FieldWorld.ViewX0(context) + CombatContext.ViewW * 0.5f;
            var y = FieldWorld.ViewY0(context) + CombatContext.ViewH * 0.5f;
            for(int k = 0; k < n; ++k)
            {
                var d = Add(context, req, p, x, y, 0f, p.Delay * k, -1);
                d.Phase = SweepPhase + k;
                d.Angle = SkillTargets.Forward;
            }
        }

        private void FireVia(CombatContext context, WeaponFireRequest req, Preset p, int n, float radius,
            SkillTargetType targetType)
        {
            if (targetType == SkillTargetType.Nearest)
            {
                FireNearest(context, req, p, global::System.Math.Max(1, n), radius, req.X, req.Y, req.Except);
                return;
            }
            var ring = req.Via.Values;
            if (n > 1 && ring.Has(AugmentValueType.Arc) && ring.Has(AugmentValueType.Distance))
            {
                var ringShot = SkillTriggers.Begin(req);
                req.Shot = ringShot;
                req.Except = null;
                var arc = ring.Get(AugmentValueType.Arc);
                var gap = ring.Get(AugmentValueType.Distance);
                for(int k = 0; k < n; ++k)
                {
                    var a = arc / n * k;
                    Add(context, req, p, req.X + (float)global::System.Math.Cos(a) * gap, req.Y + (float)global::System.Math.Sin(a) * gap,
                        radius, p.Delay, -1);
                }
                return;
            }
            if (n <= 1)
            {
                var aimed = targetType == SkillTargetType.Strongest && req.Target != null;
                Add(context, req, p, aimed ? req.Target.X : req.X, aimed ? req.Target.Y : req.Y, radius, p.Delay,
                    req.Target != null ? req.Target.Id : -1);
                return;
            }
            var shot = SkillTriggers.Begin(req);
            req.Shot = shot;
            req.Except = null;
            for(int k = 0; k < n; ++k)
            {
                var delay = p.DelayJitter > 0f ? p.Delay + context.Rand01() * p.DelayJitter : p.Delay;
                var d = Add(context, req, p, req.X, req.Y, radius, delay, req.Target != null ? req.Target.Id : -1);
                d.BaseX = p.Scatter > 0f ? WeaponCalculator.Jitter(context.Rand01(), p.Scatter) : 0f;
                d.BaseY = p.Scatter > 0f ? WeaponCalculator.Jitter(context.Rand01(), p.Scatter) : 0f;
            }
        }

        private void FireStrongest(CombatContext context, WeaponFireRequest req, Preset p, int n, float radius)
        {
            _excludeSet.Clear();
            var focus = req.Echo && req.Target != null && req.Target.Dead == false ? req.Target
                : req.Skill.Module(SkillTriggerType.Fire, SkillModuleType.BossFocus) != null ? Boss(context) : null;
            if (focus != null)
            {
                for(int k = 0; k < n; ++k)
                {
                    Add(context, req, p, focus.X, focus.Y, radius, p.Delay + req.Step * k, focus.Id);
                }
                return;
            }
            for(int k = 0; k < n; ++k)
            {
                var target = SkillTargets.Strongest(context, _excludeSet);
                if (target == null)
                {
                    return;
                }
                _excludeSet.Add(target.Id);
                Add(context, req, p, target.X, target.Y, radius, p.Delay + req.Step * k, target.Id);
            }
        }

        private void FireNearest(CombatContext context, WeaponFireRequest req, Preset p, int n, float radius, float x,
            float y, Enemy except)
        {
            _excludeSet.Clear();
            if (except != null)
            {
                _excludeSet.Add(except.Id);
            }
            for(int k = 0; k < n; ++k)
            {
                var target = SkillTargets.Nearest(context, x, y, float.MaxValue, _excludeSet);
                if (target == null)
                {
                    return;
                }
                _excludeSet.Add(target.Id);
                Add(context, req, p, target.X, target.Y, radius, p.Delay + req.Step * k, target.Id);
            }
        }

        private static Enemy Boss(CombatContext context)
        {
            Enemy best = null;
            var enemies = context.EnemyList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                var e = enemies[i];
                if ((e.Type == EnemyType.Boss || e.Elite != null || e.LegionBoss != null) && CombatCollision.Hittable(e)
                    && FieldWorld.OffView(context, e.X, e.Y, 0f) == false && (best == null || e.Hp > best.Hp))
                {
                    best = e;
                }
            }
            return best;
        }

        private void FireScatter(CombatContext context, WeaponFireRequest req, Preset p, int n, float radius, bool all)
        {
            _pickedList.Clear();
            SkillTargets.Visible(context, _pickedList);
            if (_pickedList.Count == 0)
            {
                return;
            }
            var count = all ? _pickedList.Count : global::System.Math.Min(n, _pickedList.Count);
            var placed = 0;
            while (placed < count && _pickedList.Count > 0)
            {
                var index = all ? 0 : (int)(context.Rand01() * _pickedList.Count) % _pickedList.Count;
                var target = _pickedList[index];
                _pickedList.RemoveAt(index);
                Add(context, req, p, target.X, target.Y, radius, p.Delay + req.Step * placed, -1);
                placed++;
            }
        }

        private MethodField Add(CombatContext context, WeaponFireRequest req, Preset p, float x, float y, float radius,
            float delay, int targetId)
        {
            var d = context.Pools.MethodFields.Get();
            d.MethodPath = req.MethodPath;
            d.VisualPath = req.VisualPath;
            d.Source = req.Source;
            d.X = x;
            d.Y = y;
            d.Radius = radius;
            d.Dmg = req.Dmg;
            d.Life = delay;
            d.Age = 0f;
            d.TargetId = targetId;
            d.ExceptId = req.Except != null && delay <= 0f ? req.Except.Id : -1;
            d.Shot = SkillTriggers.Begin(req);
            d.Shot.Pending++;
            _dropList.Add(d);
            return d;
        }

        void IWeaponMethod.Tick(CombatContext context, DamageSystem damage, float dt)
        {
            for(int i = _dropList.Count - 1; i >= 0; --i)
            {
                var d = _dropList[i];
                if (d.TargetId >= 0)
                {
                    var target = CombatTargets.ById(context, d.TargetId);
                    if (target != null && target.Dead == false)
                    {
                        d.X = target.X + d.BaseX;
                        d.Y = target.Y + d.BaseY;
                    }
                    else if (d.Lock)
                    {
                        var next = SkillTargets.Nearest(context, d.X, d.Y, d.Radius * 3f, null);
                        if (next == null)
                        {
                            Cancel(context, damage, d);
                            _dropList.RemoveAt(i);
                            continue;
                        }
                        d.TargetId = next.Id;
                    }
                    else
                    {
                        d.TargetId = -1;
                    }
                }
                d.Age += dt;
                d.Life -= dt;
                if (d.Life > 0f)
                {
                    continue;
                }

                if (context.Over == false)
                {
                    if (d.Shot != null)
                    {
                        Explode(context, damage, d);
                    }
                    else
                    {
                        for(int j = context.EnemyList.Count - 1; j >= 0; --j)
                        {
                            if (j >= context.EnemyList.Count)
                            {
                                continue;
                            }
                            var e = context.EnemyList[j];
                            if (CombatCollision.Hittable(e) && CombatCollision.Circle(d.X, d.Y, d.Radius, e.X, e.Y, e.R))
                            {
                                CombatHit.DealTo(context, damage, e, d.Dmg, _source);
                            }
                        }
                    }
                    CombatFx.Shake(context, Params(d.MethodPath).ShakeAmount);
                }

                context.Pools.Release(d);
                _dropList.RemoveAt(i);
            }
        }

        private static void Cancel(CombatContext context, DamageSystem damage, MethodField d)
        {
            var shot = d.Shot;
            var x = d.X;
            var y = d.Y;
            var angle = d.Angle;
            context.Pools.Release(d);
            shot.Pending--;
            if (shot.Pending <= 0)
            {
                SkillTriggers.End(context, damage, shot, x, y, angle);
            }
        }

        private void Explode(CombatContext context, DamageSystem damage, MethodField d)
        {
            var shot = d.Shot;
            if (d.Phase >= SweepPhase)
            {
                Sweep(context, damage, d);
            }
            else if (d.Phase == RiftPhase)
            {
                Rift(context, damage, d);
            }
            else
            {
                var except = d.ExceptId >= 0 ? CombatTargets.ById(context, d.ExceptId) : null;
                var target = d.TargetId >= 0 ? CombatTargets.ById(context, d.TargetId) : null;
                if (target != null && target != except && CombatCollision.Hittable(target)
                    && CombatCollision.Circle(d.X, d.Y, d.Radius, target.X, target.Y, target.R))
                {
                    SkillTriggers.Hit(context, damage, shot, target, d.Dmg, d.Angle);
                    except = target;
                }
                if (target == null || d.MethodPath != SkillPresets.MethodOf(AugmentKindType.Lightning))
                {
                    SkillTriggers.Splash(context, damage, shot, d.X, d.Y, d.Radius, d.Dmg, except);
                }
                SkillTriggers.Fork(context, damage, shot, d.X, d.Y, d.Radius);
                if (SkillEffects.Spawn(context, shot, d.VisualPath, d.X, d.Y, SkillTargets.Forward, null) == false)
                {
                    var burst = WeaponVisualResolver.BurstOf(d.VisualPath, out var burstScale);
                    CombatFx.AddPop(context, burst, d.X, d.Y, d.Radius * burstScale, SkillTargets.Forward);
                }
                SkillTriggers.Burst(context, damage, shot, d.X, d.Y, d.Radius, SkillTargets.Forward, except);
            }
            shot.Pending--;
            if (shot.Pending <= 0)
            {
                SkillTriggers.End(context, damage, shot, d.X, d.Y, d.Angle);
            }
        }

        private void Sweep(CombatContext context, DamageSystem damage, MethodField d)
        {
            _pickedList.Clear();
            SkillTargets.Visible(context, _pickedList);
            for(int i = 0; i < _pickedList.Count; ++i)
            {
                var e = _pickedList[i];
                if (CombatCollision.Hittable(e) == false)
                {
                    continue;
                }
                SkillTriggers.Hit(context, damage, d.Shot, e, d.Dmg, d.Angle);
            }
            SkillEffects.Strike(context, d.Shot, d.VisualPath, d.X, d.Y, d.Angle, CombatContext.ViewW * 0.5f, d.Phase - SweepPhase);
        }

        void IWeaponMethodRenderSource.Collect(List<MethodRenderItem> output)
        {
            for(int i = 0; i < _dropList.Count; ++i)
            {
                var e = _dropList[i];
                if (e.Shot != null && SkillEffects.Has(e.VisualPath))
                {
                    if (SkillEffects.Warns(e.VisualPath))
                    {
                        output.Add(new MethodRenderItem
                        {
                            Owner = e,
                            X = e.X,
                            Y = e.Y,
                            Angle = SkillTargets.Forward,
                            Radius = e.Radius,
                            Fade = 1f,
                            VisualPath = e.VisualPath,
                            Color = e.Shot.Skill.ColorType,
                        });
                    }
                    continue;
                }
                var p = Params(e.MethodPath);
                var total = e.Age + e.Life;
                var remain = total > 0f ? 1f - e.Age / total : 0f;
                var fall = 1f - (1f - remain) * (1f - remain);
                var item = new MethodRenderItem();
                item.X = e.X + p.FallX * fall;
                item.Y = e.Y + p.FallY * fall;
                item.Angle = p.FallX == 0f && p.FallY == 0f ? e.Angle : (float)global::System.Math.Atan2(-p.FallY, -p.FallX);
                item.Radius = e.Radius;
                item.VisualPath = e.VisualPath;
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

            var data = GameRoot.Instance.WeaponMethodDropDataContainer.Get(key);
            p.Count = (int)data.Count;
            p.Delay = data.DelaySeconds;
            p.DelayJitter = data.DelayJitterSeconds;
            p.BlastRadius = data.BlastRadius;
            p.Scatter = data.Scatter;
            p.ShakeAmount = data.ShakeAmount;
            p.RowGap = data.RowGap;
            p.FallX = data.FallX;
            p.FallY = data.FallY;

            _keyParamDict[key] = p;
            return p;
        }

        private struct Preset
        {
            public int Count;
            public float Delay;
            public float DelayJitter;
            public float BlastRadius;
            public float Scatter;
            public float ShakeAmount;
            public float RowGap;
            public float FallX;
            public float FallY;
        }
    }
}
