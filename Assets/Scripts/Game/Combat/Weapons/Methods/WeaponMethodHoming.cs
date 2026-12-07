using System;
using Game.Core;
using System.Collections.Generic;

namespace Game.Combat
{
    public class WeaponMethodHoming : IWeaponMethod, IWeaponMethodRenderSource
    {
        private struct Preset
        {
            public int Count;
            public float FormDistance;
            public float FormArc;
            public float LaunchAngleOffset;
            public bool LaunchAlternate;
            public float LaunchSpeed;
            public float LaunchAcceleration;
            public float LaunchSeconds;
            public float TurnRampSeconds;
            public float OriginSpreadX;
            public float FormTime;
            public float FormLerp;
            public int LockMax;
            public int PerTarget;
            public float LockRange;
            public float DiveSpeed;
            public float Turn;
            public float Life;
            public float HitRadius;
            public float ReformDelay;
            public int TurnMode;
            public float TurnGain;
            public float TurnCurve;
            public float LeadTime;
            public int Retarget;
            public float RetargetRange;
            public float AimOffset;
            public float BeamWidth;
            public float BeamLife;
            public float Rehit;
            public int MaxHits;
            public float WanderTurn;
            public float WanderChange;
            public bool ScreenBounce;
            public float ScreenMargin;
            public float IdleSearch;
            public bool RetargetNearest;
            
            public WeaponOriginType OriginType;
        }
        
        private const int PhaseForm = 0;
        private const int PhaseWait = 1;
        private const int PhaseDive = 2;
        private const int PhaseLaunch = 3;
        private const int PhaseWander = 4;
        private const int PhaseStraight = 5;
        private const int ElementCount = 4;
        private const int TurnModeError = 1;
        private const int TurnModeLos = 2;

        private PlayerState _sortOrigin;


        private List<HomingBolt> _boltList = new List<HomingBolt>(32);
        private Dictionary<string, Preset> _keyParamDict = new Dictionary<string, Preset>(4);
        private List<string> _prefixList = new List<string>(4);
        private List<HomingBolt> _waitingList = new List<HomingBolt>(32);
        private Comparison<Enemy> _byDistance;
        private List<Enemy> _candidateList = new List<Enemy>(64);
        private Dictionary<int, int> _idTakenDict = new Dictionary<int, int>(16);


        public WeaponMethodHoming()
        {
            _byDistance = CompareByDistance;
        }

        void IWeaponMethodRenderSource.Collect(List<MethodRenderItem> output)
        {
            for(int i = 0; i < _boltList.Count; ++i)
            {
                var e = _boltList[i];
                SkillEffects.Track(output, e, 0, e.Shot, e.VisualPath, e.X, e.Y, e.Angle, e.R);
                var item = new MethodRenderItem();
                item.X = e.X;
                item.Y = e.Y;
                item.Angle = e.Angle;
                item.Radius = e.R;
                item.VisualPath = e.VisualPath;
                output.Add(item);
            }
        }

        void IWeaponMethod.Setup(CombatContext context)
        {
            _keyParamDict.Clear();
            for(int i = 0; i < _boltList.Count; ++i)
            {
                context.Pools.HomingBolts.Release(_boltList[i]);
            }
            _boltList.Clear();
        }

        private HashSet<int> _reboundSet = new HashSet<int>();

        public void Bolts(CombatSkill skill, List<HomingBolt> output)
        {
            for(int i = 0; i < _boltList.Count; ++i)
            {
                if (_boltList[i].Shot != null && _boltList[i].Shot.Skill == skill)
                {
                    output.Add(_boltList[i]);
                }
            }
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

            var marked = req.Skill != null && req.Via == null ? SkillCombos.Marked(context, req.Skill) : null;
            if (marked != null)
            {
                req.Angle = (float)Math.Atan2(marked.Y - req.Y, marked.X - req.X);
            }
            var back = req.Angle + WeaponCalculator.Pi;
            var launch = p.LaunchAngleOffset;

            for(int i = 0; i < n; ++i)
            {
                var b = context.Pools.HomingBolts.Get();
                b.MethodPath = req.MethodPath;
                b.VisualPath = req.VisualPath;
                b.FormAngle = WeaponCalculator.FanAngle(0f, i, n, p.FormArc);
                b.FormDistance = p.FormDistance;
                b.Dmg = req.Dmg;
                b.R = p.HitRadius * (req.SizeScale > 0f ? req.SizeScale : 1f);
                b.Life = p.Life * (req.LifeScale > 0f ? req.LifeScale : 1f);
                b.HitCap = (int)Math.Ceiling(p.MaxHits * (req.HitScale > 0f ? req.HitScale : 1f));
                b.PierceLeft = req.Skill != null ? req.Jumps : 0;
                b.Main = ElpisAttack.IsMainShot(req.Source);
                b.Pierce = b.Main ? req.PierceCount : 0;
                b.Source = req.Source;
                b.Shot = SkillTriggers.Begin(req);
                b.Element = b.Shot != null && b.Shot.Companion != null && b.Shot.Companion.Values.Has(AugmentValueType.BurnSeconds)
                    ? i % ElementCount + 1
                    : 0;
                b.VisualPath = ElementVisual(b.Element, b.VisualPath);
                b.BlastRadius = req.BlastRadius;
                b.TurnScale = req.TurnSpeed > 0f ? req.TurnSpeed : 1f;
                b.SpeedScale = SkillTriggers.SpeedOf(req);

                if (p.LaunchSeconds > 0f)
                {
                    var side = p.LaunchAlternate && i % 2 == 1 ? -1f : 1f;
                    Origin(context, p, req, side, out var ox, out var oy, out var oa);
                    b.X = ox;
                    b.Y = oy;
                    b.Angle = oa + launch * side;
                    b.Speed = p.LaunchSpeed;
                    b.Phase = PhaseLaunch;
                    b.PhaseT = p.LaunchSeconds;
                }
                else
                {
                    b.X = req.X + (float)Math.Cos(back + b.FormAngle) * (p.FormDistance * 0.35f);
                    b.Y = req.Y + (float)Math.Sin(back + b.FormAngle) * (p.FormDistance * 0.35f);
                    b.Angle = back + b.FormAngle;
                    b.Phase = PhaseForm;
                    b.PhaseT = p.FormTime;
                }
                b.TargetId = -1;
                b.HasLos = false;
                context.DamageLog.Tally(b.Shot != null ? b.Shot.Source : b.Source, "Launches", 1.0);
                b.AimOffsetX = p.AimOffset > 0f ? WeaponCalculator.Jitter(context.Rand01(), p.AimOffset) : 0f;
                b.AimOffsetY = p.AimOffset > 0f ? WeaponCalculator.Jitter(context.Rand01(), p.AimOffset) : 0f;
                _boltList.Add(b);
            }
        }

        void IWeaponMethod.Tick(CombatContext context, DamageSystem damage, float dt)
        {
            if (_boltList.Count == 0)
            {
                return;
            }

            for(int i = _boltList.Count - 1; i >= 0; --i)
            {
                var b = _boltList[i];
                var p = Params(b.MethodPath);
                SkillFields.Trail(context, b.Shot, b.X, b.Y);

                b.Life -= dt;
                b.Age += dt;
                if (b.Life <= 0f)
                {
                    Remove(context, i);
                    continue;
                }

                if (b.PhaseT > 0f)
                {
                    b.PhaseT -= dt;
                }

                if (b.Phase == PhaseLaunch)
                {
                    b.Speed = Math.Min(p.DiveSpeed, b.Speed + p.LaunchAcceleration * dt);
                    var launchStep = b.Speed * b.SpeedScale * dt;
                    b.Traveled += launchStep;
                    b.X += (float)Math.Cos(b.Angle) * launchStep;
                    b.Y += (float)Math.Sin(b.Angle) * launchStep;
                    if (b.PhaseT <= 0f)
                    {
                        var found = Pick(context, b, p, p.LockRange);
                        if (found != null)
                        {
                            b.TargetId = found.Id;
                            b.HasLos = false;
                            b.Phase = PhaseDive;
                        }
                        else if (p.WanderTurn > 0f)
                        {
                            StartWander(b, p);
                        }
                        else
                        {
                            b.PhaseT = p.ReformDelay;
                        }
                    }
                    continue;
                }

                if (b.Phase == PhaseStraight)
                {
                    if (Straight(context, damage, b, p, dt))
                    {
                        Remove(context, i);
                    }
                    continue;
                }

                if (b.Phase == PhaseWander)
                {
                    if (Wander(context, b, p, dt))
                    {
                        Remove(context, i);
                    }
                    continue;
                }

                if (b.Phase == PhaseForm)
                {
                    Follow(context, b, p, dt);
                    if (b.PhaseT <= 0f)
                    {
                        b.Phase = PhaseWait;
                    }
                    continue;
                }

                if (b.Phase == PhaseWait)
                {
                    Follow(context, b, p, dt);
                    continue;
                }

                if (Dive(context, damage, b, p, dt))
                {
                    Remove(context, i);
                }
            }

            Assign(context);
        }

        private Preset Params(string methodPath)
        {
            var key = methodPath ?? string.Empty;
            if (_keyParamDict.TryGetValue(key, out var p))
            {
                return p;
            }

            
            var data = GameRoot.Instance.WeaponMethodHomingDataContainer.Get(key);
            p.Count = (int)data.Count;
            p.FormDistance = data.FormDistance;
            p.FormArc = data.FormArc;
            p.FormTime = data.FormSeconds;
            p.FormLerp = data.FormLerp;
            p.LockMax = (int)data.MaxLockCount;
            p.PerTarget = (int)data.CountPerTarget;
            p.LockRange = data.LockRange;
            p.DiveSpeed = data.DiveSpeed;
            p.Turn = data.TurnRate;
            p.Life = data.LifeSeconds;
            p.HitRadius = data.HitRadius;
            p.ReformDelay = data.ReformDelaySeconds;
            p.TurnMode = (int)data.TurnMode;
            p.TurnGain = data.TurnGain;
            p.TurnCurve = data.TurnCurve;
            p.LeadTime = data.LeadSeconds;
            p.Retarget = (int)data.RetargetEnabled;
            p.RetargetRange = data.RetargetRange;
            p.AimOffset = data.AimOffset;
            p.BeamWidth = data.BeamWidth;
            p.BeamLife = data.BeamLife;
            p.Rehit = data.RehitSeconds;
            p.MaxHits = data.MaxHitCount;
            p.WanderTurn = data.WanderTurnRate;
            p.WanderChange = data.WanderChangeSeconds;
            p.ScreenBounce = data.ScreenBounceEnabled != 0;
            p.ScreenMargin = data.ScreenMargin;
            p.IdleSearch = data.IdleSearchSeconds;
            p.RetargetNearest = data.RetargetNearestEnabled != 0;
            p.LaunchAngleOffset = data.LaunchAngleOffset;
            p.LaunchAlternate = data.LaunchAlternate;
            p.LaunchSpeed = data.LaunchSpeed;
            p.LaunchAcceleration = data.LaunchAcceleration;
            p.LaunchSeconds = data.LaunchSeconds;
            p.TurnRampSeconds = data.TurnRampSeconds;
            p.OriginType = data.OriginType;
            p.OriginSpreadX = data.OriginSpreadX;

            _keyParamDict[key] = p;
            return p;
        }

        private void Origin(CombatContext context, Preset p, WeaponFireRequest req, float side,
            out float x, out float y, out float angle)
        {
            x = req.X;
            y = req.Y;
            angle = req.Angle;
            if (p.OriginType == WeaponOriginType.Elpis)
            {
                x += p.OriginSpreadX * side;
                return;
            }

            var spread = p.OriginSpreadX > 0f ? WeaponCalculator.Jitter(context.Rand01(), p.OriginSpreadX) : 0f;
            if (p.OriginType == WeaponOriginType.ScreenBottom)
            {
                x = CombatContext.ViewW * 0.5f + spread;
                y = CombatContext.ViewH + p.HitRadius;
                angle = -WeaponCalculator.Pi * 0.5f;
                return;
            }
            if (p.OriginType == WeaponOriginType.ScreenTop)
            {
                x = CombatContext.ViewW * 0.5f + spread;
                y = -p.HitRadius;
                angle = WeaponCalculator.Pi * 0.5f;
                return;
            }
            x = side < 0f ? -p.HitRadius : CombatContext.ViewW + p.HitRadius;
            y = CombatContext.ViewH * 0.5f + spread;
            angle = side < 0f ? 0f : WeaponCalculator.Pi;
        }

        private void Follow(CombatContext context, HomingBolt b, Preset p, float dt)
        {
            var pl = context.PlayerState;
            var back = pl.Angle + WeaponCalculator.Pi + b.FormAngle;
            var tx = pl.X + (float)Math.Cos(back) * b.FormDistance;
            var ty = pl.Y + (float)Math.Sin(back) * b.FormDistance;

            var k = WeaponCalculator.LerpFactor(p.FormLerp, dt);
            b.X += (tx - b.X) * k;
            b.Y += (ty - b.Y) * k;
            b.Angle = back;
        }

        private bool Dive(CombatContext context, DamageSystem damage, HomingBolt b, Preset p, float dt)
        {
            var e = CombatTargets.ById(context, b.TargetId);
            if (e == null || Lost(context, e))
            {
                e = p.Retarget != 0 ? Pick(context, b, p, p.RetargetRange) : null;
                if (e == null)
                {
                    b.TargetId = -1;
                    b.HasLos = false;
                    if (p.WanderTurn > 0f)
                    {
                        StartWander(b, p);
                        return false;
                    }
                    b.Phase = p.LaunchSeconds > 0f ? PhaseLaunch : PhaseWait;
                    b.PhaseT = p.ReformDelay;
                    return false;
                }
                b.TargetId = e.Id;
                b.HasLos = false;
            }

            float ax;
            float ay;
            EnemyVelocity(context, e, out var evx, out var evy);
            WeaponCalculator.LeadPoint(b.X, b.Y, e.X + b.AimOffsetX, e.Y + b.AimOffsetY,
                evx, evy, p.DiveSpeed, p.LeadTime, out ax, out ay);

            var los = (float)Math.Atan2(ay - b.Y, ax - b.X);
            b.TurnT += dt;
            var ramp = p.TurnRampSeconds > 0f ? Math.Min(1f, b.TurnT / p.TurnRampSeconds) : 1f;
            var baseStep = p.Turn * b.TurnScale * SkillCombos.MarkedTurn(context, b.Shot, e) * dt;
            var maxStep = p.TurnMode == 0 ? baseStep * ramp : WeaponCalculator.CloseTurn(baseStep * ramp, baseStep,
                (b.Speed <= 0f ? p.DiveSpeed : b.Speed) * b.SpeedScale * dt, e.X - b.X, e.Y - b.Y);
            var facingAway = WeaponCalculator.AngleDelta(b.Angle, los) > WeaponCalculator.Pi * 0.5f;

            if (p.TurnMode == TurnModeError)
            {
                b.Angle = WeaponCalculator.TurnByError(b.Angle, los, maxStep, p.TurnGain, p.TurnCurve);
            }
            else if (p.TurnMode == TurnModeLos && b.HasLos && facingAway == false)
            {
                b.Angle = WeaponCalculator.TurnByLosRate(b.Angle, los, b.LastLos, maxStep, p.TurnGain, dt);
            }
            else
            {
                b.Angle = WeaponCalculator.TurnToward(b.Angle, los, maxStep);
            }
            b.LastLos = los;
            b.HasLos = true;

            b.Speed = b.Speed <= 0f
                ? p.DiveSpeed
                : Math.Min(p.DiveSpeed, b.Speed + p.LaunchAcceleration * dt);
            var dist = b.Speed * b.SpeedScale * dt;
            b.Traveled += dist;
            var px = b.X;
            var py = b.Y;
            b.X += (float)Math.Cos(b.Angle) * dist;
            b.Y += (float)Math.Sin(b.Angle) * dist;

            if (p.TurnMode != 0
                && FieldWorld.Leaving(context, b.X, b.Y, (float)Math.Cos(b.Angle), (float)Math.Sin(b.Angle), SkillTriggers.DrawnReach(b.R, b.VisualPath)))
            {
                return true;
            }

            if (p.BeamWidth > 0f)
            {
                CombatFx.AddBeam(context, px, py, b.X, b.Y, p.BeamWidth, p.BeamLife, 56, 214, 255,
                    BeamVariantType.Laser);
            }

            if (context.Over)
            {
                return false;
            }

            if (CombatCollision.Hittable(e) == false || CombatCollision.Circle(b.X, b.Y, b.R, e.X, e.Y, e.R) == false)
            {
                return false;
            }
            return Impact(context, damage, b, p, e);
        }

        private bool Impact(CombatContext context, DamageSystem damage, HomingBolt b, Preset p, Enemy e)
        {
            var gone = ImpactCore(context, damage, b, p, e);
            b.Hits++;
            return gone || (b.HitCap > 0 && b.Hits >= b.HitCap);
        }

        private bool Straight(CombatContext context, DamageSystem damage, HomingBolt b, Preset p, float dt)
        {
            var dist = p.DiveSpeed * b.SpeedScale * dt;
            b.Traveled += dist;
            b.X += (float)Math.Cos(b.Angle) * dist;
            b.Y += (float)Math.Sin(b.Angle) * dist;
            if (FieldWorld.Leaving(context, b.X, b.Y, (float)Math.Cos(b.Angle), (float)Math.Sin(b.Angle), SkillTriggers.DrawnReach(b.R, b.VisualPath)))
            {
                return true;
            }
            var enemies = context.EnemyList;
            for(int i = enemies.Count - 1; i >= 0; --i)
            {
                if (i >= enemies.Count)
                {
                    continue;
                }
                var e = enemies[i];
                if (CombatCollision.Hittable(e) == false || Recent(b, e.Id)
                    || CombatCollision.Circle(b.X, b.Y, b.R, e.X, e.Y, e.R) == false)
                {
                    continue;
                }
                Remember(b, e, p);
                if (Strike(context, damage, b, e))
                {
                    return true;
                }
            }
            return false;
        }

        private static void Remember(HomingBolt b, Enemy e, Preset p)
        {
            b.LastId = e.Id;
            if (b.RecentCount < b.RecentId.Length)
            {
                b.RecentId[b.RecentCount] = e.Id;
                b.RecentUntil[b.RecentCount] = b.Age + p.Rehit;
                b.RecentCount++;
            }
        }

        private bool Strike(CombatContext context, DamageSystem damage, HomingBolt b, Enemy e)
        {
            SkillTriggers.Hit(context, damage, b.Shot, e, b.Dmg, b.Angle);
            Elemental(context, e, b);
            b.Hits++;
            b.PierceLeft--;
            return b.PierceLeft <= 0;
        }

        private static readonly string[] ElementVisualArray =
        {
            null,
            "Weapon/Visual/Skill/BabyDragonFire",
            "Weapon/Visual/Skill/BabyDragonLightning",
            "Weapon/Visual/Skill/BabyDragonPoison",
            "Weapon/Visual/Skill/BabyDragonIce",
        };

        private static string ElementVisual(int element, string fallback)
        {
            if (element <= 0 || element >= ElementVisualArray.Length)
            {
                return fallback;
            }
            return GameRoot.Instance.WeaponVisualDataContainer.ContainsPath(ElementVisualArray[element]) ? ElementVisualArray[element] : fallback;
        }

        private static void Elemental(CombatContext context, Enemy e, HomingBolt b)
        {
            if (b.Element <= 0 || b.Shot == null || b.Shot.Companion == null)
            {
                return;
            }
            var module = b.Shot.Companion;
            var v = module.Values;
            switch (b.Element)
            {
                case 1:
                    var burn = SkillStatus.Debuff(SkillEffectType.Burn);
                    SkillStatus.Burn(context, e, v.Get(AugmentValueType.BurnSeconds), CombatSkills.Unit(context) * burn.DamagePerSecondRatio, module.Source);
                    break;
                case 2:
                    SkillStatus.Paralyze(context, e, v.Get(AugmentValueType.StunSeconds));
                    break;
                case 3:
                    SkillStatus.Poison(context, e, v.Get(AugmentValueType.Seconds));
                    break;
                case 4:
                    SkillStatus.Freeze(context, e, v.Get(AugmentValueType.FreezeSeconds));
                    break;
            }
        }

        private bool ImpactCore(CombatContext context, DamageSystem damage, HomingBolt b, Preset p, Enemy e)
        {
            if (b.Shot != null && b.PierceLeft > 0)
            {
                Remember(b, e, p);
                if (Strike(context, damage, b, e))
                {
                    return true;
                }
                b.Phase = PhaseStraight;
                b.TargetId = -1;
                return false;
            }
            if (b.Shot != null)
            {
                Elemental(context, e, b);
                SkillTriggers.Hit(context, damage, b.Shot, e, b.Dmg, b.Angle);
                if (b.BlastRadius > 0f)
                {
                    var blast = b.BlastRadius * SkillTriggers.Flown(b.Shot, b.Traveled);
                    var splashed = SkillTriggers.Splash(context, damage, b.Shot, b.X, b.Y, blast, b.Dmg, e);
                    context.DamageLog.Tally(b.Shot.Source, "Blasts", 1.0);
                    context.DamageLog.Tally(b.Shot.Source, "BlastHits", splashed + 1);
                    SkillEffects.Pop(context, b.Shot, b, b.VisualPath, b.X, b.Y, blast, b.Angle);
                    SkillTriggers.Burst(context, damage, b.Shot, b.X, b.Y, blast, b.Angle, e);
                    return PierceOn(context, b, p, e) == false;
                }
                if (PierceOn(context, b, p, e))
                {
                    return false;
                }
                b.LastId = e.Id;
                if (b.RecentCount < b.RecentId.Length)
                {
                    b.RecentId[b.RecentCount] = e.Id;
                    b.RecentUntil[b.RecentCount] = b.Age + p.Rehit;
                    b.RecentCount++;
                }
                var rebound = SkillTriggers.Rebound(b.Shot, SkillTriggerType.Hit);
                b.TargetId = rebound != null ? e.Id : -1;
                b.HasLos = false;
                return false;
            }
            CombatHit.Strike(context, damage, e, b.Dmg, b.Source);
            if (b.Main == false)
            {
                return true;
            }
            if (b.Pierce <= 0)
            {
                return true;
            }
            b.Pierce--;
            _reboundSet.Clear();
            _reboundSet.Add(e.Id);
            var after = SkillTargets.Nearest(context, b.X, b.Y, p.RetargetRange, _reboundSet);
            if (after == null)
            {
                return true;
            }
            b.TargetId = after.Id;
            b.HasLos = false;
            return false;
        }

        private bool PierceOn(CombatContext context, HomingBolt b, Preset p, Enemy e)
        {
            if (b.Shot.Pierce == 0)
            {
                return false;
            }
            if (b.Shot.Pierce > 0)
            {
                b.Shot.Pierce--;
            }
            _reboundSet.Clear();
            _reboundSet.Add(e.Id);
            var next = SkillTargets.Nearest(context, b.X, b.Y, p.RetargetRange, _reboundSet);
            if (next == null)
            {
                return false;
            }
            b.TargetId = next.Id;
            b.HasLos = false;
            return true;
        }

        private void EnemyVelocity(CombatContext context, Enemy e, out float vx, out float vy)
        {
            vx = 0f;
            vy = 0f;
            if (e.Speed <= 0f)
            {
                return;
            }
            var pl = context.PlayerState;
            var dx = pl.X - e.X;
            var dy = pl.Y - e.Y;
            var d = WeaponCalculator.LengthOrOne(dx, dy);
            vx = dx / d * e.Speed;
            vy = dy / d * e.Speed;
        }

        private void StartWander(HomingBolt b, Preset p)
        {
            b.Phase = PhaseWander;
            b.WanderAngle = b.Angle;
            b.WanderT = p.WanderChange;
            b.SearchT = p.IdleSearch;
            b.Speed = p.DiveSpeed;
        }

        private bool Wander(CombatContext context, HomingBolt b, Preset p, float dt)
        {
            b.WanderT -= dt;
            if (b.WanderT <= 0f)
            {
                b.WanderT = p.WanderChange;
                b.WanderAngle = b.Angle + (context.Rand01() - 0.5f) * WeaponCalculator.Pi * 1.5f;
            }
            if (p.ScreenBounce && FieldWorld.OffVisible(context, b.X, b.Y, -p.ScreenMargin))
            {
                var cx = FieldWorld.ViewX0(context) + CombatContext.ViewW * 0.5f;
                var cy = FieldWorld.ViewY0(context) + CombatContext.ViewH * 0.5f;
                b.WanderAngle = (float)Math.Atan2(cy - b.Y, cx - b.X) + (context.Rand01() - 0.5f) * 0.6f;
                b.WanderT = p.WanderChange;
            }
            b.Angle = WeaponCalculator.TurnToward(b.Angle, b.WanderAngle, p.WanderTurn * dt);
            var dist = p.DiveSpeed * b.SpeedScale * dt;
            b.Traveled += dist;
            b.X += (float)Math.Cos(b.Angle) * dist;
            b.Y += (float)Math.Sin(b.Angle) * dist;
            if (p.ScreenBounce == false
                && FieldWorld.Leaving(context, b.X, b.Y, (float)Math.Cos(b.Angle), (float)Math.Sin(b.Angle), SkillTriggers.DrawnReach(b.R, b.VisualPath)))
            {
                return true;
            }
            b.SearchT -= dt;
            if (b.SearchT > 0f)
            {
                return false;
            }
            b.SearchT = p.IdleSearch;
            var found = Pick(context, b, p, p.LockRange);
            if (found != null)
            {
                b.TargetId = found.Id;
                b.HasLos = false;
                b.TurnT = 0f;
                b.Phase = PhaseDive;
            }
            return false;
        }

        private Enemy Pick(CombatContext context, HomingBolt b, Preset p, float range)
        {
            var skill = b.Shot != null ? b.Shot.Skill : null;
            var marked = skill != null && b.Shot.Main ? SkillCombos.Marked(context, skill) : null;
            if (marked != null && Lost(context, marked) == false && marked.Id != b.LastId && Recent(b, marked.Id) == false)
            {
                return marked;
            }
            var series = skill != null && skill.BreakthroughSet.Contains(SkillBreakthroughType.CuttingWindSeries);
            _avoidId = series && b.Shot.Echo ? skill.SeriesLockId : -1;
            var found = p.RetargetNearest ? PickNearest(context, b, range) : PickRandom(context, b, range);
            if (found == null && _avoidId >= 0)
            {
                _avoidId = -1;
                found = p.RetargetNearest ? PickNearest(context, b, range) : PickRandom(context, b, range);
            }
            _avoidId = -1;
            if (series && b.Shot.Echo == false && found != null)
            {
                skill.SeriesLockId = found.Id;
            }
            return found;
        }

        private int _avoidId = -1;

        private Enemy PickNearest(CombatContext context, HomingBolt b, float range)
        {
            Enemy best = null;
            var bestSq = range * range;
            for(int i = 0; i < context.EnemyList.Count; ++i)
            {
                var e = context.EnemyList[i];
                if (Lost(context, e) || e.Id == b.LastId || e.Id == _avoidId || Recent(b, e.Id))
                {
                    continue;
                }
                var dx = e.X - b.X;
                var dy = e.Y - b.Y;
                var sq = dx * dx + dy * dy;
                if (sq <= bestSq)
                {
                    bestSq = sq;
                    best = e;
                }
            }
            return best;
        }

        private Enemy PickRandom(CombatContext context, HomingBolt b, float range)
        {
            _candidateList.Clear();
            var rangeSq = range * range;
            for(int i = 0; i < context.EnemyList.Count; ++i)
            {
                var e = context.EnemyList[i];
                if (Lost(context, e) || e.Id == b.LastId || e.Id == _avoidId || Recent(b, e.Id))
                {
                    continue;
                }
                var dx = e.X - b.X;
                var dy = e.Y - b.Y;
                if (dx * dx + dy * dy <= rangeSq)
                {
                    _candidateList.Add(e);
                }
            }
            if (_candidateList.Count == 0)
            {
                return null;
            }
            return _candidateList[Math.Min(_candidateList.Count - 1, (int)(context.Rand01() * _candidateList.Count))];
        }

        private static bool Recent(HomingBolt b, int id)
        {
            for(int i = 0; i < b.RecentCount; ++i)
            {
                if (b.RecentId[i] == id && b.RecentUntil[i] > b.Age)
                {
                    return true;
                }
            }
            return false;
        }

        private void Assign(CombatContext context)
        {
            if (context.Over || context.EnemyList.Count == 0)
            {
                return;
            }

            _prefixList.Clear();
            for(int i = 0; i < _boltList.Count; ++i)
            {
                var b = _boltList[i];
                if (b.Phase != PhaseWait || b.PhaseT > 0f)
                {
                    continue;
                }
                var key = b.MethodPath;
                if (_prefixList.Contains(key) == false)
                {
                    _prefixList.Add(key);
                }
            }

            for(int j = 0; j < _prefixList.Count; ++j)
            {
                AssignPrefix(context, _prefixList[j]);
            }
        }

        private void AssignPrefix(CombatContext context, string prefix)
        {
            var p = Params(prefix);

            _waitingList.Clear();
            _idTakenDict.Clear();
            for(int i = 0; i < _boltList.Count; ++i)
            {
                var b = _boltList[i];
                if (b.MethodPath != prefix)
                {
                    continue;
                }
                if (b.Phase == PhaseWait && b.PhaseT <= 0f)
                {
                    _waitingList.Add(b);
                    continue;
                }
                if (b.Phase == PhaseDive && b.TargetId >= 0)
                {
                    _idTakenDict.TryGetValue(b.TargetId, out var held);
                    _idTakenDict[b.TargetId] = held + 1;
                }
            }
            if (_waitingList.Count == 0)
            {
                return;
            }

            var pl = context.PlayerState;
            var rangeSq = p.LockRange * p.LockRange;

            _candidateList.Clear();
            for(int i = 0; i < context.EnemyList.Count; ++i)
            {
                var e = context.EnemyList[i];
                if (Lost(context, e))
                {
                    continue;
                }
                var dx = e.X - pl.X;
                var dy = e.Y - pl.Y;
                if (dx * dx + dy * dy <= rangeSq)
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

            var locks = Math.Min(Math.Max(1, p.LockMax), _candidateList.Count);
            var per = Math.Max(1, p.PerTarget);
            var wi = 0;

            for(int t = 0; t < locks && wi < _waitingList.Count; ++t)
            {
                var target = _candidateList[t];
                _idTakenDict.TryGetValue(target.Id, out var held);
                for(int k = held; k < per && wi < _waitingList.Count; ++k)
                {
                    var b = _waitingList[wi];
                    wi++;
                    b.TargetId = target.Id;
                    b.Phase = PhaseDive;
                }
            }

            for(int t = 0; wi < _waitingList.Count; ++t)
            {
                var b = _waitingList[wi];
                wi++;
                b.TargetId = _candidateList[t % locks].Id;
                b.Phase = PhaseDive;
            }
        }

        private static bool Lost(CombatContext context, Enemy e)
        {
            return CombatCollision.Hittable(e) == false || FieldWorld.OffView(context, e.X, e.Y, 0f);
        }

        private void Remove(CombatContext context, int index)
        {
            context.Pools.HomingBolts.Release(_boltList[index]);
            _boltList.RemoveAt(index);
        }

        private int CompareByDistance(Enemy a, Enemy b)
        {
            var distA = WeaponCalculator.GetDistance(a.X, _sortOrigin.X, a.Y, _sortOrigin.Y);
            var distB = WeaponCalculator.GetDistance(b.X,  _sortOrigin.X, b.Y, _sortOrigin.Y);
            return distA.CompareTo(distB);
        }
    }
}
