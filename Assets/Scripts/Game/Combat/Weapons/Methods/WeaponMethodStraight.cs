using System;
using Game.Core;
using System.Collections.Generic;

namespace Game.Combat
{
    public class WeaponMethodStraight : IWeaponMethod
    {
        private int _side;

        private Dictionary<string, Preset> _keyParamDict = new Dictionary<string, Preset>(4);

        void IWeaponMethod.Setup(CombatContext context)
        {
            _keyParamDict.Clear();
        }

        void IWeaponMethod.Fire(CombatContext context, DamageSystem damage, WeaponFireRequest req)
        {
            if (context.Over)
            {
                return;
            }

            var p = Params(req.MethodPath);
            var n = Math.Max(1, req.Count);
            var speed = (req.Speed > 0f ? req.Speed : p.Speed) * SkillTriggers.SpeedOf(req);
            var radius = req.Radius > 0f ? req.Radius : p.Radius;
            if (req.Skill != null)
            {
                FireSkill(context, req, p, n, speed,
                    radius * (req.SizeScale > 0f ? req.SizeScale : 1f));
                return;
            }

            radius *= req.SizeScale > 0f ? req.SizeScale : 1f;
            if (req.ColumnLayout)
            {
                FireColumns(context, req, p, n, speed, radius);
                return;
            }

            if (p.BarrelGap > 0f && req.FanLayout == false)
            {
                FireBarrels(context, req, p, Math.Max(1, p.BarrelPairs) + n - 1, speed, radius);
                return;
            }

            var spread = req.FanLayout ? req.FanSpread : p.Spread;
            for(int i = 0; i < n; ++i)
            {
                var a = spread > 0f ? WeaponCalculator.FanAngle(req.Angle, i, n, spread) : req.Angle;
                DeployWeapons.AddAllyShot(context, req.X, req.Y, a, speed, req.Dmg, DeployWeapons.FlyOff, radius, req.Source,
                    req.PierceCount, req.Explosive, req.Side, req.Drone,
                    p.WeaveFrequency, p.WeaveAmplitude, i * p.WeavePhaseOffset,
                    req.CritChance, req.CritMultiplier, 0f);
            }
        }

        void IWeaponMethod.Tick(CombatContext context, DamageSystem damage, float dt)
        {
        }

        private void FireSkill(CombatContext context, WeaponFireRequest req, Preset p, int n, float speed, float radius)
        {
            if (p.BarrelGap <= 0f)
            {
                var bonus = SkillTriggers.ArcBonus(req);
                var lanes = SkillTriggers.Sides(req, out var arc) + 1;
                var sx = -(float)Math.Sin(req.Angle);
                var sy = (float)Math.Cos(req.Angle);
                for(int i = 0; i < n; ++i)
                {
                    var parallel = req.Via != null && req.Via.Data.SkillBreakthroughType == SkillBreakthroughType.CuttingWindSplit;
                    var fan = req.Via != null && req.Arc > 0f && parallel == false;
                    var shift = parallel ? (i - (n - 1) * 0.5f) * radius * 2.5f
                        : p.Spread > 0f || fan ? 0f : (i - (n - 1) * 0.5f) * p.BarrelStep;
                    var center = fan ? WeaponCalculator.FanAngle(req.Angle, i, n, req.Arc)
                        : p.Spread > 0f ? WeaponCalculator.FanAngle(req.Angle, i, n, p.Spread) : req.Angle;
                    for(int k = 0; k < lanes; ++k)
                    {
                        var a = WeaponCalculator.FanAngle(center, k, lanes, arc);
                        var shot = SkillTriggers.Begin(req);
                        var life = DeployWeapons.FlyOff;
                        if (req.Via != null)
                        {
                            shot.BlastRadius = req.BlastRadius;
                            shot.Pierce = req.BlastRadius > 0f ? 0 : -1;
                            var reach = req.Via.Values.Get(AugmentValueType.Distance);
                            life = reach > 0f && speed > 0f ? reach / speed : DeployWeapons.FlyOff;
                        }
                        var pr = SkillTriggers.Shoot(context, req, shot, req.X + sx * shift, req.Y + sy * shift, a, speed,
                            req.Dmg * SkillTriggers.ArcScale(bonus, a - req.Angle), life, radius);
                        Weave(pr, p, i);
                        Arm(pr, req.Skill);
                    }
                }
                return;
            }
            var nx = -(float)Math.Sin(req.Angle);
            var ny = (float)Math.Cos(req.Angle);
            var pairs = Math.Max(1, p.BarrelPairs) + Math.Max(1, n / 2) - 1;
            for(int i = 0; i < pairs; ++i)
            {
                Projectile left = null;
                for(int j = -1; j <= 1; j += 2)
                {
                    var off = WeaponCalculator.BarrelOffset(p.BarrelGap, p.BarrelStep, i, j);
                    var slot = j < 0 ? pairs - 1 - i : pairs + i;
                    var shot = SkillTriggers.Shoot(context, req, SkillTriggers.Begin(req), req.X + nx * off, req.Y + ny * off,
                        req.Angle, speed, req.Dmg, DeployWeapons.FlyOff, radius);
                    Weave(shot, p, slot);
                    Arm(shot, req.Skill);
                    if (left == null)
                    {
                        left = shot;
                        continue;
                    }
                    left.Shot.Partner = shot;
                    left.Shot.PartnerSide = SkillTriggers.SideOf(left, shot);
                }
            }
        }

        private static void Arm(Projectile pr, CombatSkill skill)
        {
            var v = skill.Branch;
            pr.Bounce = (int)v.Get(AugmentValueType.Bounce);
            if (v.Has(AugmentValueType.Distance) && v.Has(AugmentValueType.GrowthRatio))
            {
                pr.Shot.FarRatio = v.Get(AugmentValueType.GrowthRatio);
                pr.Shot.FarDistance = v.Get(AugmentValueType.Distance);
            }
        }

        private static void Weave(Projectile shot, Preset p, int slot)
        {
            shot.WeaveFrequency = p.WeaveFrequency;
            shot.WeaveAmplitude = p.WeaveAmplitude;
            shot.WeavePhase = slot * p.WeavePhaseOffset;
        }

        private void FireColumns(CombatContext context, WeaponFireRequest req, Preset p, int n,
            float speed, float radius)
        {
            var nx = -(float)Math.Sin(req.Angle);
            var ny = (float)Math.Cos(req.Angle);
            var bx = -(float)Math.Cos(req.Angle);
            var by = -(float)Math.Sin(req.Angle);
            var gap = WeaponCalculator.ColumnGap(req.ColumnGap, req.ColumnSpanMax, n);
            var tiers = req.ColumnTierRadiusMultiplierArray;

            for(int i = 0; i < n; ++i)
            {
                var side = WeaponCalculator.ColumnOffset(gap, i, n);
                var back = WeaponCalculator.ColumnBackset(req.ColumnStagger, i, n);
                var r = radius;
                var tier = 1;
                if (tiers != null && tiers.Length > 0 && req.ColumnTierMax > 1)
                {
                    tier = WeaponCalculator.ColumnTier(req.ColumnTierMax, i, n);
                    r *= tiers[tier - 1 < tiers.Length ? tier - 1 : tiers.Length - 1];
                }
                var shot = DeployWeapons.AddAllyShot(context, req.X + nx * side + bx * back,
                    req.Y + ny * side + by * back, req.Angle, speed, req.Dmg, DeployWeapons.FlyOff, r, req.Source,
                    req.PierceCount, req.Explosive, req.Side, req.Drone,
                    p.WeaveFrequency, p.WeaveAmplitude, i * p.WeavePhaseOffset,
                    req.CritChance, req.CritMultiplier, 0f);
                shot.Tier = tier;
            }
        }

        private void FireBarrels(CombatContext context, WeaponFireRequest req, Preset p, int pairs,
            float speed, float radius)
        {
            var nx = -(float)Math.Sin(req.Angle);
            var ny = (float)Math.Cos(req.Angle);
            _side = 1 - _side;

            var slots = pairs * 2;
            for(int i = 0; i < pairs; ++i)
            {
                for(int j = -1; j <= 1; j += 2)
                {
                    var off = WeaponCalculator.BarrelOffset(p.BarrelGap, p.BarrelStep, i, j);
                    var slot = j < 0 ? pairs - 1 - i : pairs + i;
                    var a = p.Spread > 0f
                        ? WeaponCalculator.FanAngle(req.Angle, slot, slots, p.Spread)
                        : req.Angle;
                    if (p.Jitter > 0f)
                    {
                        a = WeaponCalculator.ScatterAngle(a, context.Rand01(), p.Jitter);
                    }

                    a += _side != 0 ? p.SideBias : -p.SideBias;
                    DeployWeapons.AddAllyShot(context, req.X + nx * off, req.Y + ny * off, a, speed, req.Dmg,
                        DeployWeapons.FlyOff, radius, req.Source,
                        req.PierceCount, req.Explosive, req.Side, req.Drone,
                        p.WeaveFrequency, p.WeaveAmplitude, slot * p.WeavePhaseOffset,
                        req.CritChance, req.CritMultiplier, 0f);
                }
            }
        }

        private Preset Params(string methodPath)
        {
            var key = methodPath ?? string.Empty;
            if (_keyParamDict.TryGetValue(key, out var p))
            {
                return p;
            }

            var data = GameRoot.Instance.WeaponMethodStraightDataContainer.Get(key);
            p.Speed = data.Speed;
            p.Radius = data.Radius;
            p.Spread = data.Spread;
            p.BarrelPairs = (int)data.BarrelPairs;
            p.BarrelGap = data.BarrelGap;
            p.BarrelStep = data.BarrelStep;
            p.SideBias = data.SideBias;
            p.WeaveFrequency = data.WeaveFrequency;
            p.WeaveAmplitude = data.WeaveAmplitude;
            p.WeavePhaseOffset = data.WeavePhaseOffset;
            p.Jitter = data.Jitter;

            _keyParamDict[key] = p;
            return p;
        }

        private struct Preset
        {
            public float Speed;
            public float Radius;
            public float Spread;
            public int BarrelPairs;
            public float BarrelGap;
            public float BarrelStep;
            public float SideBias;
            public float WeaveFrequency;
            public float WeaveAmplitude;
            public float WeavePhaseOffset;
            public float Jitter;
        }
    }
}
