using System;
using System.Collections.Generic;
using Game.DataLoader;
using Game.System;
using Game.Core;
using Game.Utility;

namespace Game.Combat
{
    public static class ElpisUltimate
    {
        private const int IgnoreArmorPen = 9999;

        private const float HoldFadeSeconds = 0.25f;

        private const float RewindSeconds = 0.8f;

        private const float InstantHoldSeconds = 0.4f;

        private const float HeadSeconds = 0.35f;

        private const float TrailTickSeconds = 0.5f;

        private const float FlashSeconds = 0.12f;

        private const float VineRadius = 300f;

        private const float LineHalfThickness = 14f;

        private const float LiftSeconds = 0.35f;

        private const float LiftSpeedScreens = 5f;

        private const float ChainLinkSteps = 2f;

        public static bool TimeStopped => GameManager.Instance.ElpisMgr.Run.ActiveKind == ElpisUltimateType.TimeStop;

        private static readonly List<float> _pointRadiusList = new List<float>(32);

        private static readonly List<int> _sweptIdList = new List<int>(32);

        private static readonly List<int> _liftIdList = new List<int>(32);

        private static readonly List<float> _liftYList = new List<float>(32);

        private static readonly List<int> _frostIdList = new List<int>(64);

        private static readonly Dictionary<int, float> _frostBank = new Dictionary<int, float>(64);

        private static readonly List<Enemy> _sortList = new List<Enemy>(32);

        private static readonly Comparison<Enemy> _hpDescending = (a, b) => b.Hp.CompareTo(a.Hp);

        private static float _headY;

        private static float _lineY;

        private static float _trailDamage;

        public static float BabyShotDamage;

        public static bool HasTarget(CombatContext context, ElpisUltimateType kind)
        {
            switch (GameRoot.Instance.UltimateDataContainer.Get(kind).NeedType)
            {
                case UltimateNeedType.HpMissing:
                    return context.PlayerState.Hp < context.PlayerState.MaxHp - 0.01f;

                case UltimateNeedType.EnemyBullet:
                    for(int i = 0; i < context.EnemyShotList.Count; ++i)
                    {
                        var shot = context.EnemyShotList[i];
                        if (shot.Removed == false && FieldWorld.OffVisible(context, shot.X, shot.Y, 0f) == false)
                        {
                            return true;
                        }
                    }
                    return false;

                default:
                    if (context.Chart.On)
                    {
                        return true;
                    }
                    for(int i = 0; i < context.EnemyList.Count; ++i)
                    {
                        var e = context.EnemyList[i];
                        if (CombatCollision.Hittable(e) && FieldWorld.OffVisible(context, e.X, e.Y, 0f) == false)
                        {
                            return true;
                        }
                    }
                    return false;
            }
        }

        public static float Value(ElpisUltimateType ultimateType, UltimateValueType valueType)
        {
            return GameRoot.Instance.UltimateValueDataContainer.Get(ultimateType, valueType);
        }

        private static bool Has(ElpisUltimateType ultimateType, UltimateValueType valueType)
        {
            return GameRoot.Instance.UltimateValueDataContainer.Has(ultimateType, valueType);
        }

        public static float ShotTimeScale()
        {
            return TimeStopped ? Value(ElpisUltimateType.TimeStop, UltimateValueType.Slow) : 1f;
        }

        public static bool AttackHeld(CombatContext context, Enemy e)
        {
            return AttackHeldAt(e.Y);
        }

        public static bool AttackHeldAt(float y)
        {
            return GameManager.Instance.ElpisMgr.Run.ActiveKind == ElpisUltimateType.Barrier && y < _lineY;
        }

        public static void BankFrost(Enemy e, float amount)
        {
            if (e.Frosted && _frostBank.ContainsKey(e.Id))
            {
                _frostBank[e.Id] += amount;
            }
        }

        public static Enemy ToughestInView(CombatContext context, int rank)
        {
            _sortList.Clear();
            for(int i = 0; i < context.EnemyList.Count; ++i)
            {
                var e = context.EnemyList[i];
                if (CombatCollision.Hittable(e) && FieldWorld.OffVisible(context, e.X, e.Y, 0f) == false)
                {
                    _sortList.Add(e);
                }
            }
            if (_sortList.Count == 0)
            {
                return null;
            }
            _sortList.Sort(_hpDescending);
            return _sortList[rank % _sortList.Count];
        }

        private static float VisibleTop(CombatContext context)
        {
            return ViewCenterY(context) - CombatContext.VisibleHeight * 0.5f;
        }

        private static bool Tough(Enemy e)
        {
            return e.LegionBoss != null || e.Elite != null || e.Type == EnemyType.Boss;
        }

        private static bool Seen(CombatContext context, Enemy e)
        {
            return CombatCollision.Hittable(e) && FieldWorld.OffVisible(context, e.X, e.Y, 0f) == false;
        }

        public static void Execute(CombatContext context, DamageSystem damage, ElpisRunState run,
            ElpisData elpis, float power)
        {
            if (context.Over)
            {
                return;
            }

            var utility = ElpisManager.UtilityPower(power);
            var p = context.PlayerState;
            var s = context.Stats;
            var kind = elpis.UltimateType;

            run.ClearActive();
            run.ActiveName = elpis.UltimateName;
            ElpisShouts.BeginCutin(context, elpis.Id);
            run.ActivePower = power;
            run.ActiveVisualPath = elpis.UltimateVisualPath;
            run.ActiveColor = elpis.UltimateColorType;
            run.CastKind = kind;

            run.ActiveDamage = Has(kind, UltimateValueType.DamagePerSecondSeconds)
                ? BaseDps(s) * Value(kind, UltimateValueType.DamagePerSecondSeconds) * power : 0f;
            if (Has(kind, UltimateValueType.InvulnerableSeconds))
            {
                run.Invuln = Math.Max(run.Invuln,
                    Value(kind, UltimateValueType.InvulnerableSeconds));
            }
            context.Fx.UltimatePointList.Clear();
            _pointRadiusList.Clear();
            _sweptIdList.Clear();

            switch (kind)
            {
                case ElpisUltimateType.Photon:
                    run.ActiveX = p.X;
                    run.ActiveY = p.Y - CombatMuzzle.Forward(context, 0);
                    _headY = run.ActiveY;
                    _trailDamage = BaseDps(s) * Value(kind, UltimateValueType.TrailDamagePerSecondSeconds) * power
                        * TrailTickSeconds / Value(kind, UltimateValueType.TrailSeconds);
                    Begin(run, kind, Value(kind, UltimateValueType.TrailSeconds));
                    CombatFx.Flash(context, FlashSeconds);
                    break;

                case ElpisUltimateType.Heal:
                    Begin(run, kind, Value(kind, UltimateValueType.DurationSeconds) * utility);
                    break;

                case ElpisUltimateType.Barrier:
                {
                    _lineY = VisibleTop(context) + CombatContext.VisibleHeight * Value(kind, UltimateValueType.LineFraction);
                    Begin(run, kind, Value(kind, UltimateValueType.DurationSeconds) * utility);
                    var enemies = context.EnemyList;
                    for(int i = 0; i < enemies.Count; ++i)
                    {
                        var e = enemies[i];
                        if (Seen(context, e) && e.Y < _lineY)
                        {
                            context.Fx.UltimatePointList.Add(new CombatSpinePoint { X = e.X, Y = e.Y });
                            _pointRadiusList.Add(e.R);
                        }
                    }
                    break;
                }

                case ElpisUltimateType.Repair:
                    _frostIdList.Clear();
                    _frostBank.Clear();
                    Begin(run, kind, Value(kind, UltimateValueType.DurationSeconds) * utility);
                    FreezeInView(context, run);
                    break;

                case ElpisUltimateType.MeteorShower:
                    Begin(run, kind, InstantHoldSeconds);
                    Chain(context, damage, run, kind);
                    break;

                case ElpisUltimateType.EventHorizon:
                {
                    Begin(run, kind, LiftSeconds);
                    var radius = Value(kind, UltimateValueType.Radius);
                    var stun = Value(kind, UltimateValueType.StunSeconds);
                    var topY = VisibleTop(context);
                    run.ActiveX = p.X;
                    run.ActiveY = p.Y;
                    _liftIdList.Clear();
                    _liftYList.Clear();
                    var enemies = context.EnemyList;
                    for(int i = 0; i < enemies.Count; ++i)
                    {
                        var e = enemies[i];
                        if (Seen(context, e) == false || CombatCollision.Circle(p.X, p.Y, radius, e.X, e.Y, 0f) == false)
                        {
                            continue;
                        }
                        if (Tough(e))
                        {
                            DealTo(damage, e, run.ActiveDamage, run.ActiveName);
                            continue;
                        }
                        SkillStatus.Halt(e, stun + LiftSeconds);
                        _liftIdList.Add(e.Id);
                        _liftYList.Add(topY + e.R);
                    }
                    break;
                }

                case ElpisUltimateType.BabyDragon:
                {
                    var duration = Value(kind, UltimateValueType.DurationSeconds);
                    var count = Value(kind, UltimateValueType.Count);
                    var shotsEach = Value(kind, UltimateValueType.Burst) * duration / Value(kind, UltimateValueType.FireCooldown);
                    BabyShotDamage = run.ActiveDamage / Math.Max(1f, count * shotsEach);
                    Begin(run, kind, duration);
                    if (ElpisUltimateBabyDragons.Cast(context, power))
                    {
                        CombatFx.Shake(context, CombatShakeType.UltimateBabyDragon);
                    }
                    break;
                }

                case ElpisUltimateType.TimeStop:
                {
                    var duration = Value(kind, UltimateValueType.DurationSeconds) * utility;
                    Begin(run, kind, duration);
                    run.BuffFire = Value(kind, UltimateValueType.FireBuff);
                    run.BuffSpeed = 0f;
                    run.BuffRemain = duration;
                    GameEvents.RaiseStatsInvalidated();
                    CombatAugmentStats.Refresh(context);
                    break;
                }

                case ElpisUltimateType.Judgment:
                {
                    Begin(run, kind, InstantHoldSeconds);
                    var amount = p.MaxHp * Value(kind, UltimateValueType.HealFraction) * utility;
                    if (CombatAugments.Has(context, AugmentKindType.Overheal))
                    {
                        p.HealOver(amount);
                    }
                    else
                    {
                        p.Heal(amount);
                    }
                    break;
                }

            }
        }

        public static void Mimic(CombatContext context, DamageSystem damage, ElpisRunState run, float amount, float x, float y)
        {
            if (run.ActiveKind.HasValue == false || context.Over)
            {
                return;
            }
            if (run.ActiveDamage > 0f)
            {
                var target = CombatTargets.NearestInView(context, x, y);
                if (target != null)
                {
                    DealTo(damage, target, run.ActiveDamage * amount, run.ActiveName);
                }
            }
            SkillEffects.Ultimate(context, run.ActiveVisualPath, run.ActiveColor, x, y, SkillTargets.Forward, 0f, true);
        }

        private static void Chain(CombatContext context, DamageSystem damage, ElpisRunState run, ElpisUltimateType kind)
        {
            var p = context.PlayerState;
            var radius = Value(kind, UltimateValueType.Radius);
            var count = (int)Value(kind, UltimateValueType.ChainCount);
            var gold = Value(kind, UltimateValueType.GoldMultiplier);
            var at = CombatTargets.NearestInView(context, p.X, p.Y);
            var fromX = p.X;
            var fromY = p.Y;
            for(int n = 0; n < count && at != null; ++n)
            {
                for(int k = 1; k <= ChainLinkSteps; ++k)
                {
                    var t = k / (ChainLinkSteps + 1f);
                    SkillEffects.Ultimate(context, run.ActiveVisualPath, run.ActiveColor, fromX + (at.X - fromX) * t,
                        fromY + (at.Y - fromY) * t, SkillTargets.Forward, 0f, false);
                }
                SkillEffects.Ultimate(context, run.ActiveVisualPath, run.ActiveColor, at.X, at.Y, SkillTargets.Forward, at.R, true);
                _sweptIdList.Add(at.Id);
                var before = at.Gold;
                at.Gold = before * gold;
                DealTo(damage, at, run.ActiveDamage, run.ActiveName);
                if (at.Dead == false)
                {
                    at.Gold = before;
                }
                fromX = at.X;
                fromY = at.Y;
                Enemy next = null;
                var best = radius * radius;
                for(int i = 0; i < context.EnemyList.Count; ++i)
                {
                    var e = context.EnemyList[i];
                    if (Seen(context, e) == false || _sweptIdList.Contains(e.Id))
                    {
                        continue;
                    }
                    var dx = e.X - fromX;
                    var dy = e.Y - fromY;
                    var d = dx * dx + dy * dy;
                    if (d <= best)
                    {
                        best = d;
                        next = e;
                    }
                }
                at = next;
            }
        }

        private static void FreezeInView(CombatContext context, ElpisRunState run)
        {
            var remain = run.ActiveDuration - run.ActiveTime + HoldFadeSeconds;
            var path = GameRoot.Instance.UltimateConfigDataContainer.Data.IceCoverVisualPath;
            var enemies = context.EnemyList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                var e = enemies[i];
                if (e.Frosted || Seen(context, e) == false)
                {
                    continue;
                }
                e.Frosted = true;
                e.FreezeT = Math.Max(e.FreezeT, remain);
                SkillStatus.Halt(e, remain);
                _frostIdList.Add(e.Id);
                _frostBank[e.Id] = 0f;
                SkillEffects.Ultimate(context, path, run.ActiveColor, e.X, e.Y, SkillTargets.Forward, e.R, false, remain);
            }
        }

        private static void Shatter(CombatContext context, DamageSystem damage, ElpisRunState run)
        {
            for(int i = 0; i < _frostIdList.Count; ++i)
            {
                var e = CombatTargets.ById(context, _frostIdList[i]);
                if (e == null || e.Dead)
                {
                    continue;
                }
                e.Frosted = false;
                e.FreezeT = 0f;
                e.StunT = 0f;
                _frostBank.TryGetValue(e.Id, out var banked);
                SkillEffects.Ultimate(context, run.ActiveVisualPath, run.ActiveColor, e.X, e.Y, SkillTargets.Forward, e.R, true);
                DealTo(damage, e, run.ActiveDamage + banked, run.ActiveName);
            }
            _frostIdList.Clear();
            _frostBank.Clear();
        }

        public static void TickActive(CombatContext context, DamageSystem damage, ElpisRunState run, float dt)
        {
            context.Fx.UltimateItemList.Clear();
            context.Fx.ZoneFade = 0f;
            if (context.Over)
            {
                return;
            }

            var config = GameRoot.Instance.ElpisConfigDataContainer.Data;
            var p = context.PlayerState;
            if (run.CastKind.HasValue)
            {
                CastVisual(context, run, run.CastKind.Value);
                run.CastKind = null;
            }
            if (run.ActiveKind.HasValue == false)
            {
                return;
            }
            run.ActiveTime += dt;
            run.ActiveAccum += dt;

            switch (run.ActiveKind.Value)
            {
                case ElpisUltimateType.Photon:
                    TickPhoton(context, damage, run, dt);
                    break;

                case ElpisUltimateType.Heal:
                {
                    var tick = Value(ElpisUltimateType.Heal, UltimateValueType.TickSeconds);
                    while (run.ActiveAccum >= tick)
                    {
                        run.ActiveAccum -= tick;
                        var amount = p.MaxHp * Value(ElpisUltimateType.Heal, UltimateValueType.HealFraction)
                            * ElpisManager.UtilityPower(run.ActivePower);
                        if (CombatAugments.Has(context, AugmentKindType.Overheal))
                        {
                            p.HealOver(amount);
                        }
                        else
                        {
                            p.Heal(amount);
                        }
                        SkillEffects.Ultimate(context, run.ActiveVisualPath, run.ActiveColor, p.X, p.Y, SkillTargets.Forward, VineRadius, true);
                    }
                    break;
                }

                case ElpisUltimateType.Repair:
                    FreezeInView(context, run);
                    break;

                case ElpisUltimateType.EventHorizon:
                    TickLift(context, damage, run, dt);
                    break;
            }

            HoldVisual(context, run, config);

            if (run.ActiveTime >= run.ActiveDuration)
            {
                var kind = run.ActiveKind.Value;
                if (kind == ElpisUltimateType.BabyDragon)
                {
                    Finish(context, damage, run);
                }
                else if (kind == ElpisUltimateType.Repair)
                {
                    Shatter(context, damage, run);
                }
                run.ClearActive();
                if (kind == ElpisUltimateType.TimeStop)
                {
                    run.ClearBuff();
                    GameEvents.RaiseStatsInvalidated();
                    CombatAugmentStats.Refresh(context);
                }
            }
        }

        private static float PhotonHalfWidth(CombatContext context)
        {
            return CombatCollision.ElpisRadius(context) * Value(ElpisUltimateType.Photon, UltimateValueType.WidthMultiplier);
        }

        private static void TickPhoton(CombatContext context, DamageSystem damage, ElpisRunState run, float dt)
        {
            run.ActiveX = context.PlayerState.X;
            run.ActiveY = context.PlayerState.Y - CombatMuzzle.Forward(context, 0);
            var halfWidth = PhotonHalfWidth(context);
            var topY = VisibleTop(context);
            _headY = Math.Max(topY, _headY - (run.ActiveY - topY) / HeadSeconds * dt);
            var enemies = context.EnemyList;
            for(int i = enemies.Count - 1; i >= 0; --i)
            {
                if (i >= enemies.Count)
                {
                    continue;
                }
                var e = enemies[i];
                if (Seen(context, e) == false || Math.Abs(e.X - run.ActiveX) > halfWidth + e.R)
                {
                    continue;
                }
                if (e.Y - e.R <= run.ActiveY && e.Y + e.R >= _headY && _sweptIdList.Contains(e.Id) == false)
                {
                    _sweptIdList.Add(e.Id);
                    SkillEffects.Ultimate(context, run.ActiveVisualPath, run.ActiveColor, e.X, e.Y, SkillTargets.Forward, e.R, true);
                    DealTo(damage, e, run.ActiveDamage, run.ActiveName);
                }
            }
            while (run.ActiveAccum >= TrailTickSeconds)
            {
                run.ActiveAccum -= TrailTickSeconds;
                for(int i = enemies.Count - 1; i >= 0; --i)
                {
                    if (i >= enemies.Count)
                    {
                        continue;
                    }
                    var e = enemies[i];
                    if (Seen(context, e) && Math.Abs(e.X - run.ActiveX) <= halfWidth + e.R && e.Y <= run.ActiveY)
                    {
                        DealTo(damage, e, _trailDamage, run.ActiveName);
                    }
                }
            }
        }

        private static void TickLift(CombatContext context, DamageSystem damage, ElpisRunState run, float dt)
        {
            var speed = CombatContext.ViewH * LiftSpeedScreens;
            var stun = Value(ElpisUltimateType.EventHorizon, UltimateValueType.StunSeconds);
            for(int i = _liftIdList.Count - 1; i >= 0; --i)
            {
                var e = CombatTargets.ById(context, _liftIdList[i]);
                if (e == null || e.Dead)
                {
                    _liftIdList.RemoveAt(i);
                    _liftYList.RemoveAt(i);
                    continue;
                }
                e.Y = Math.Max(_liftYList[i], e.Y - speed * dt);
                if (e.Y <= _liftYList[i])
                {
                    SkillEffects.Ultimate(context, run.ActiveVisualPath, run.ActiveColor, e.X, e.Y, SkillTargets.Forward, e.R, true);
                    e.StunT = Math.Max(e.StunT, stun);
                    _liftIdList.RemoveAt(i);
                    _liftYList.RemoveAt(i);
                    DealTo(damage, e, run.ActiveDamage, run.ActiveName);
                }
            }
        }

        private static void Finish(CombatContext context, DamageSystem damage, ElpisRunState run)
        {
            Enemy toughest = null;
            var enemies = context.EnemyList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                var e = enemies[i];
                if (CombatCollision.Hittable(e) && FieldWorld.OffVisible(context, e.X, e.Y, 0f) == false
                    && (toughest == null || e.Hp > toughest.Hp))
                {
                    toughest = e;
                }
            }
            if (toughest == null)
            {
                return;
            }
            var dmg = BaseDps(context.Stats) * Value(ElpisUltimateType.BabyDragon, UltimateValueType.FinishDamagePerSecondSeconds)
                * run.ActivePower;
            DealTo(damage, toughest, dmg, run.ActiveName);
        }

        private static void CastVisual(CombatContext context, ElpisRunState run, ElpisUltimateType kind)
        {
            var p = context.PlayerState;
            switch (kind)
            {
                case ElpisUltimateType.Heal:
                    SkillEffects.Ultimate(context, run.ActiveVisualPath, run.ActiveColor, p.X, p.Y, SkillTargets.Forward, VineRadius, false);
                    break;

                case ElpisUltimateType.Judgment:
                    SkillEffects.Ultimate(context, run.ActiveVisualPath, run.ActiveColor, p.X, p.Y, SkillTargets.Forward, VeilRadius(), false);
                    break;

                case ElpisUltimateType.EventHorizon:
                    SkillEffects.Ultimate(context, run.ActiveVisualPath, run.ActiveColor, run.ActiveX, run.ActiveY,
                        SkillTargets.Forward, 0f, true);
                    break;

                case ElpisUltimateType.Repair:
                    SkillEffects.Ultimate(context, run.ActiveVisualPath, run.ActiveColor, p.X, p.Y, SkillTargets.Forward, 0f, false);
                    SkillEffects.Ultimate(context, run.ActiveVisualPath, run.ActiveColor, p.X, p.Y, SkillTargets.Forward, 0f, true);
                    break;

                case ElpisUltimateType.Barrier:
                {
                    var marks = context.Fx.UltimatePointList;
                    var path = GameRoot.Instance.UltimateConfigDataContainer.Data.FallingRockVisualPath;
                    for(int i = 0; i < marks.Count; ++i)
                    {
                        SkillEffects.Ultimate(context, path, run.ActiveColor, marks[i].X, marks[i].Y, SkillTargets.Forward,
                            MarkRadius(i), false);
                    }
                    marks.Clear();
                    break;
                }
            }
        }

        private static void HoldVisual(CombatContext context, ElpisRunState run, ElpisConfigData config)
        {
            var p = context.PlayerState;
            var fade = Math.Min(1f, Math.Max(0f, (run.ActiveDuration - run.ActiveTime) / HoldFadeSeconds));
            switch (run.ActiveKind.Value)
            {
                case ElpisUltimateType.Photon:
                    SkillEffects.HoldUltimate(context, run, run.ActiveVisualPath, run.ActiveColor, run.ActiveX, run.ActiveY,
                        SkillTargets.Forward, PhotonHalfWidth(context), Math.Max(1f, run.ActiveY - _headY), fade);
                    break;

                case ElpisUltimateType.Heal:
                    SkillEffects.HoldUltimate(context, run, run.ActiveVisualPath, run.ActiveColor, p.X, p.Y,
                        SkillTargets.Forward, VineRadius, 0f, fade);
                    break;

                case ElpisUltimateType.Barrier:
                    context.Fx.ZoneFade = fade;
                    context.Fx.ZoneAlpha = Value(ElpisUltimateType.Barrier, UltimateValueType.AreaAlpha);
                    context.Fx.ZoneY0 = VisibleTop(context);
                    context.Fx.ZoneY1 = _lineY;
                    context.Fx.ZoneColor = run.ActiveColor;
                    SkillEffects.HoldUltimate(context, run, run.ActiveVisualPath, run.ActiveColor, FieldWorld.ViewX0(context), _lineY,
                        0f, LineHalfThickness, CombatContext.ViewW, fade);
                    break;

                case ElpisUltimateType.Repair:
                    SkillEffects.HoldUltimate(context, run, run.ActiveVisualPath, run.ActiveColor, ViewCenterX(context),
                        ViewCenterY(context), SkillTargets.Forward, VeilRadius(), 0f, fade);
                    break;

                case ElpisUltimateType.TimeStop:
                    SkillEffects.HoldUltimate(context, run, run.ActiveVisualPath, run.ActiveColor, ViewCenterX(context),
                        ViewCenterY(context), SkillTargets.Forward, VeilRadius(), 0f,
                        Math.Min(1f, Math.Max(0f, (run.ActiveDuration - run.ActiveTime) / RewindSeconds)));
                    break;

                case ElpisUltimateType.EventHorizon:
                    SkillEffects.HoldUltimate(context, run, run.ActiveVisualPath, run.ActiveColor, run.ActiveX, run.ActiveY,
                        SkillTargets.Forward, Value(ElpisUltimateType.EventHorizon, UltimateValueType.Radius), 0f, fade);
                    break;

            }
        }

        private static float MarkRadius(int index)
        {
            return index < _pointRadiusList.Count ? _pointRadiusList[index] : 0f;
        }

        private static float ViewCenterX(CombatContext context)
        {
            return FieldWorld.ViewX0(context) + CombatContext.ViewW * 0.5f;
        }

        private static float ViewCenterY(CombatContext context)
        {
            return FieldWorld.ViewY0(context) + CombatContext.ViewH * 0.5f;
        }

        private static float VeilRadius()
        {
            var w = CombatContext.VisibleWidth;
            var h = CombatContext.VisibleHeight;
            return (float)Math.Sqrt(w * w + h * h) * 0.5f;
        }

        public static float BaseDps(StatSnapshot s)
        {
            return (float)s.BaseDamagePerSecond;
        }

        private static void Begin(ElpisRunState run, ElpisUltimateType kind, float seconds)
        {
            run.ActiveKind = kind;
            run.ActiveTime = 0f;
            run.ActiveAccum = 0f;
            run.ActiveDuration = seconds;
        }

        private static void DealTo(DamageSystem damage, Enemy e, float dmg, string src)
        {
            if (CombatCollision.Hittable(e) == false)
            {
                return;
            }
            damage.HurtEnemyByElpis(e, dmg, IgnoreArmorPen, src);
            if (e.Hp <= 0f && e.Dead == false)
            {
                damage.KillEnemy(e);
            }
        }
    }
}
