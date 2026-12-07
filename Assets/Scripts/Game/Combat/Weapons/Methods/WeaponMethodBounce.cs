using System;
using Game.Core;
using Game.Utility;
using System.Collections.Generic;

namespace Game.Combat
{
    public class WeaponMethodBounce : IWeaponMethod
    {
        private const string BodySprite = "Weapons/glow_circle";

        private const float BurstRadiusScale = 3f;

        private const float SparkLengthScale = 2.5f;

        private const float SparkWidthScale = 0.35f;

        private const float SparkLifeSeconds = 0.12f;

        private const int SparkSegments = 4;

        private const float SparkJitter = 0.18f;

        private Dictionary<string, Preset> _keyParamDict = new Dictionary<string, Preset>(4);

        private static readonly HashSet<int> _excludeSet = new HashSet<int>();

        void IWeaponMethod.Setup(CombatContext context)
        {
            _keyParamDict.Clear();
        }

        void IWeaponMethod.Fire(CombatContext context, DamageSystem damage, WeaponFireRequest req)
        {
            if (context.Over || req.Skill == null)
            {
                return;
            }
            var p = Params(req.MethodPath);
            var target = req.Target;
            if (req.Via != null)
            {
                _excludeSet.Clear();
                if (req.Except != null)
                {
                    _excludeSet.Add(req.Except.Id);
                }
                target = SkillTargets.Nearest(context, req.X, req.Y, float.MaxValue, _excludeSet);
            }
            else if (target == null)
            {
                target = SkillTargets.Nearest(context, req.X, req.Y, float.MaxValue, null);
            }
            var angle = target != null ? (float)Math.Atan2(target.Y - req.Y, target.X - req.X) : req.Angle;
            var count = Math.Max(1, req.Count);
            var speed = p.Speed * SkillTriggers.SpeedOf(req);
            var radius = p.Radius * (req.SizeScale > 0f ? req.SizeScale : 1f);
            var bounces = req.Via != null ? (int)req.Via.Values.Get(AugmentValueType.Bounce) : req.Jumps;
            for(int i = 0; i < count; ++i)
            {
                var a = angle + WeaponCalculator.FanAngle(0f, i, count, req.Arc);
                var pr = SkillTriggers.Shoot(context, req, SkillTriggers.Begin(req), req.X, req.Y, a, speed, req.Dmg, p.LifeSeconds, radius);
                pr.Candy = true;
                pr.SpritePath = BodySprite;
                pr.SpriteTint = ColorHelper.Get(req.Skill.ColorType);
                pr.Bounce = bounces;
                pr.BounceRange = req.BounceRange;
            }
        }

        void IWeaponMethod.Tick(CombatContext context, DamageSystem damage, float dt)
        {
        }

        public static void Fly(CombatContext context, Projectile pr)
        {
            var left = context.Field.CamX - CombatContext.VisibleWidth * 0.5f + pr.R;
            var right = context.Field.CamX + CombatContext.VisibleWidth * 0.5f - pr.R;
            var top = context.Field.CamY - CombatContext.VisibleHeight * 0.5f + pr.R;
            var bottom = context.Field.CamY + CombatContext.VisibleHeight * 0.5f - pr.R;
            var hit = false;
            if ((pr.X < left && pr.Vx < 0f) || (pr.X > right && pr.Vx > 0f))
            {
                pr.Vx = -pr.Vx;
                hit = true;
            }
            if ((pr.Y < top && pr.Vy < 0f) || (pr.Y > bottom && pr.Vy > 0f))
            {
                pr.Vy = -pr.Vy;
                hit = true;
            }
            Spark(context, pr);
            if (hit == false)
            {
                return;
            }
            if (pr.Bounce <= 0)
            {
                Burst(context, pr);
                pr.Removed = true;
                return;
            }
            SkillEffects.Hit(context, pr.Shot, pr, SkillEffects.VisualOf(pr.Shot), pr.X, pr.Y, pr.R, pr.BaseAngle);
            pr.Bounce--;
            pr.BaseAngle = (float)Math.Atan2(pr.Vy, pr.Vx);
            pr.HitSet.Clear();
        }

        public static bool Rebound(CombatContext context, Projectile pr, Enemy hit)
        {
            if (pr.Bounce <= 0)
            {
                Burst(context, pr);
                return false;
            }
            pr.Bounce--;
            var speed = (float)Math.Sqrt(pr.Vx * pr.Vx + pr.Vy * pr.Vy);
            var next = SkillTargets.Nearest(context, pr.X, pr.Y, pr.BounceRange, pr.HitSet);
            if (next != null)
            {
                var angle = (float)Math.Atan2(next.Y - pr.Y, next.X - pr.X);
                pr.Vx = (float)Math.Cos(angle) * speed;
                pr.Vy = (float)Math.Sin(angle) * speed;
            }
            else if (hit != null)
            {
                var nx = pr.X - hit.X;
                var ny = pr.Y - hit.Y;
                var length = (float)Math.Sqrt(nx * nx + ny * ny);
                if (length > 0f)
                {
                    nx /= length;
                    ny /= length;
                    var dot = pr.Vx * nx + pr.Vy * ny;
                    pr.Vx -= 2f * dot * nx;
                    pr.Vy -= 2f * dot * ny;
                }
            }
            pr.BaseAngle = (float)Math.Atan2(pr.Vy, pr.Vx);
            return true;
        }

        private static void Spark(CombatContext context, Projectile pr)
        {
            var angle = (float)(context.Rand01() * Math.PI * 2d);
            var reach = pr.R * SparkLengthScale;
            var tint = pr.SpriteTint;
            CombatFx.AddBolt(context, pr.X, pr.Y, pr.X + (float)Math.Cos(angle) * reach, pr.Y + (float)Math.Sin(angle) * reach,
                SparkSegments, SparkJitter, pr.R * SparkWidthScale, SparkLifeSeconds,
                (byte)(tint.r * 255f), (byte)(tint.g * 255f), (byte)(tint.b * 255f), BeamVariantType.ArcZap);
        }

        private static void Burst(CombatContext context, Projectile pr)
        {
            SkillEffects.Pop(context, pr.Shot, pr, SkillEffects.VisualOf(pr.Shot), pr.X, pr.Y, pr.R * BurstRadiusScale, pr.BaseAngle);
        }

        private Preset Params(string methodPath)
        {
            var key = methodPath ?? string.Empty;
            if (_keyParamDict.TryGetValue(key, out var p))
            {
                return p;
            }
            var data = GameRoot.Instance.WeaponMethodBounceDataContainer.Get(key);
            p.Speed = data.Speed;
            p.Radius = data.Radius;
            p.LifeSeconds = data.LifeSeconds;
            _keyParamDict[key] = p;
            return p;
        }

        private struct Preset
        {
            public float Speed;
            public float Radius;
            public float LifeSeconds;
        }
    }
}
