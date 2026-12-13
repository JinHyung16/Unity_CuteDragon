using System;
using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;

namespace Game.Combat
{
    public static class ElpisShots
    {
        private const float DegreeToRadian = (float)(Math.PI / 180.0);

        private const float BoomerangTurns = 2f;

        private const float SplitSpread = 50f * DegreeToRadian;

        public static void Shape(CombatContext context, ElpisAttackData attack, int step, int first)
        {
            var list = context.ProjectileList;
            for(int i = first; i < list.Count; ++i)
            {
                var pr = list[i];
                var index = i - first;
                var side = index % 2 == 0 ? -1f : 1f;
                switch (attack.ProjectileType)
                {
                    case ProjectileType.Weave:
                        pr.WeaveFrequency = attack.WeaveFrequency;
                        pr.WeaveAmplitude = attack.WeaveAmplitude + attack.WeaveAmplitudePerStep * step;
                        pr.WeavePhase = index % 2 == 0 ? 0f : (float)Math.PI;
                        break;
                    case ProjectileType.Converge:
                        var open = Spread(attack, step) * (index / 2 + 1);
                        pr.StraightAngle = pr.BaseAngle;
                        Aim(pr, pr.BaseAngle + side * open);
                        pr.BendFrom = pr.BaseAngle;
                        pr.BendTo = pr.BaseAngle - side * open * 2f;
                        var turn = attack.ConvergeDistance / (float)Math.Cos(open * 0.6f);
                        pr.BendAt = 0f;
                        pr.BendSeconds = turn / Math.Max(1f, pr.Speed);
                        pr.BendT = 0f;
                        pr.BendOut = false;
                        pr.StraightenAt = turn;
                        break;
                    case ProjectileType.Burst:
                        ShapeBurst(context, attack, pr);
                        break;
                    case ProjectileType.Sweep:
                        ShapeSweep(context, attack, step, pr, index);
                        break;
                    case ProjectileType.WallBounce:
                        ShapeWallBounce(attack, step, pr, index, side);
                        break;
                    case ProjectileType.Boomerang:
                        ShapeBoomerang(context, attack, pr);
                        break;
                }
            }
        }

        private const float BurstLaneFraction = 0.06f;

        private const float BurstConvergeScreens = 0.35f;

        private static void ShapeBurst(CombatContext context, ElpisAttackData attack, Projectile pr)
        {
            var side = context.Cooldowns.FireBurstIndex % 2 == 0 ? -1f : 1f;
            var lane = attack.LineGap > 0f ? attack.LineGap : CombatContext.VisibleWidth * BurstLaneFraction;
            var reach = attack.ConvergeDistance > 0f ? attack.ConvergeDistance : CombatContext.ViewH * BurstConvergeScreens;
            pr.X += side * lane;
            pr.StraightAngle = pr.BaseAngle;
            Aim(pr, (float)Math.Atan2(-reach, -side * lane));
            pr.BendFrom = pr.BaseAngle;
            pr.BendTo = pr.StraightAngle;
            pr.BendAt = (float)Math.Sqrt(reach * reach + lane * lane);
            pr.BendSeconds = 0.05f;
            pr.BendT = 0f;
            pr.BendOut = false;
        }

        private static void ShapeSweep(CombatContext context, ElpisAttackData attack, int step, Projectile pr, int index)
        {
            var arc = attack.SweepArc * DegreeToRadian * 0.5f;
            var rate = (float)(Math.PI * 2.0) / Math.Max(0.01f, attack.SweepSeconds);
            var zone = ElpisAttack.Zone(attack, step);
            var time = (float)context.Run.Elapsed;
            if (zone == 0)
            {
                Aim(pr, WeaponCalculator.SweepAngle(pr.BaseAngle, time, arc, rate));
                return;
            }
            var ratio = ElpisAttack.LayerRatioOf(attack, zone);
            var layers = ratio > 0f ? 2 : 1;
            var forward = Math.Max(1, attack.ShotCount);
            var perLayer = forward + ElpisAttack.PairOf(attack, zone);
            if (index >= perLayer * layers)
            {
                Aim(pr, pr.BaseAngle);
                return;
            }
            var layer = index / perLayer;
            var swept = WeaponCalculator.SweepAngle(pr.BaseAngle, time * (layer == 0 ? 1f : ratio), arc, rate);
            var reverse = index % perLayer >= forward;
            Aim(pr, reverse ? pr.BaseAngle * 2f - swept : swept);
        }

        private static void ShapeBoomerang(CombatContext context, ElpisAttackData attack, Projectile pr)
        {
            var turn = (int)(context.Run.Elapsed / Math.Max(0.01f, attack.FireInterval));
            pr.Boomer = 1;
            pr.BoomerOut = attack.BoomerangOutRange * CombatContext.ViewH;
            pr.BoomerCurve = attack.BoomerangCurveWidth;
            pr.BoomerSeconds = Math.Max(0.05f, attack.BoomerangReturnSeconds);
            pr.BoomerSide = turn % 2 == 0 ? -1f : 1f;
            pr.Life = Math.Max(pr.Life, pr.BoomerOut / Math.Max(1f, pr.Speed) + pr.BoomerSeconds + 1f);
        }

        public static void TurnBack(Projectile pr)
        {
            pr.Boomer = 2;
            pr.BoomerT = 0f;
            pr.BoomerX = pr.X;
            pr.BoomerY = pr.Y;
            pr.Pierce = int.MaxValue / 2;
            pr.HitSet?.Clear();
        }

        private static void FlyBoomerang(CombatContext context, Projectile pr, float dt)
        {
            pr.Spin += dt * BoomerangTurns * (float)(Math.PI * 2.0) / pr.BoomerSeconds;
            if (pr.Boomer == 1)
            {
                if (pr.Traveled >= pr.BoomerOut)
                {
                    TurnBack(pr);
                }
                return;
            }
            pr.BoomerT = Math.Min(1f, pr.BoomerT + dt / pr.BoomerSeconds);
            var t = pr.BoomerT;
            var x2 = context.PlayerState.X;
            var y2 = context.PlayerState.Y;
            var dx = x2 - pr.BoomerX;
            var dy = y2 - pr.BoomerY;
            var len = Math.Max(1f, (float)Math.Sqrt(dx * dx + dy * dy));
            var cx = (pr.BoomerX + x2) * 0.5f - dy / len * pr.BoomerSide * pr.BoomerCurve;
            var cy = (pr.BoomerY + y2) * 0.5f + dx / len * pr.BoomerSide * pr.BoomerCurve;
            var u = 1f - t;
            pr.X = u * u * pr.BoomerX + 2f * u * t * cx + t * t * x2;
            pr.Y = u * u * pr.BoomerY + 2f * u * t * cy + t * t * y2;
            var tx = 2f * u * (cx - pr.BoomerX) + 2f * t * (x2 - cx);
            var ty = 2f * u * (cy - pr.BoomerY) + 2f * t * (y2 - cy);
            pr.Vx = tx / pr.BoomerSeconds;
            pr.Vy = ty / pr.BoomerSeconds;
            pr.BaseAngle = (float)Math.Atan2(ty, tx);
            if (t >= 1f)
            {
                pr.Removed = true;
            }
        }

        private static void ShapeWallBounce(ElpisAttackData attack, int step, Projectile pr, int index, float side)
        {
            var zone = ElpisAttack.Zone(attack, step);
            if (zone == 0)
            {
                Aim(pr, pr.BaseAngle + side * Spread(attack, step));
                pr.WallBounce = attack.WallBounceCount;
                return;
            }
            var pairs = ElpisAttack.PairOf(attack, zone);
            if (index >= pairs * 2)
            {
                Aim(pr, pr.BaseAngle);
                return;
            }
            Aim(pr, pr.BaseAngle + side * Spread(attack, step) * (index / 2 + 1));
            pr.WallBounce = attack.WallBounceCount;
            pr.SplitCount = ElpisAttack.SplitOf(attack, zone);
            pr.SplitScale = (float)attack.SplitScale;
        }

        private static void Split(CombatContext context, Projectile pr)
        {
            var angle = (float)Math.Atan2(pr.Vy, pr.Vx);
            var scale = pr.SplitScale > 0f ? pr.SplitScale : 0.6f;
            for(int k = 0; k < pr.SplitCount; ++k)
            {
                var child = DeployWeapons.AddAllyShot(context, pr.X, pr.Y, WeaponCalculator.FanAngle(angle, k, pr.SplitCount, SplitSpread),
                    pr.Speed, pr.Dmg * scale, pr.Life, pr.R * scale, pr.Src, 0, pr.Explosive, pr.Side, pr.Drone);
                child.Crit = pr.Crit;
                child.SpritePath = pr.SpritePath;
                child.Length = pr.Length * scale;
                child.WidthScale = pr.WidthScale;
            }
            pr.Removed = true;
        }

        public static float MeleeReach(CombatContext context, ElpisAttackData attack, float y, bool sub = false)
        {
            var bottom = context.Field.CamY + CombatContext.VisibleHeight * 0.5f;
            var range = sub && attack.WingMeleeRange > 0f ? attack.WingMeleeRange : attack.MeleeRange;
            return Math.Max(0f, y - (bottom - range * CombatContext.ViewH));
        }

        public static bool MeleeHas(CombatContext context, ElpisAttackData attack, float x, float y, bool sub = false)
        {
            var list = context.EnemyList;
            for(int i = 0; i < list.Count; ++i)
            {
                if (InSwing(list[i], attack, x, y, MeleeReach(context, attack, y, sub)))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool Swing(CombatContext context, DamageSystem damage, ElpisAttackData attack, WeaponFireRequest req)
        {
            var reach = MeleeReach(context, attack, req.Y, req.Sub) * (req.SizeScale > 0f ? req.SizeScale : 1f);
            var killed = false;
            var list = context.EnemyList;
            for(int i = list.Count - 1; i >= 0; --i)
            {
                var e = list[i];
                if (i >= list.Count || InSwing(e, attack, req.X, req.Y, reach) == false)
                {
                    continue;
                }
                var crit = req.CritChance > 0f && context.Rand01() < req.CritChance;
                damage.HurtEnemy(e, crit ? req.Dmg * req.CritMultiplier : req.Dmg, 0, req.Source, crit, true);
                CombatHit.Flash(context, e, (float)Math.Atan2(e.Y - req.Y, e.X - req.X), e.X, e.Y);
                if (e.Hp <= 0f && e.Dead == false)
                {
                    damage.KillEnemy(e);
                    killed = true;
                }
            }
            CombatFx.AddSwipe(context, attack.ProjectilePath, req.X, req.Y, reach, attack.MeleeSweepDegrees * DegreeToRadian, attack.MeleeSweepSeconds, req.Sub == false);
            return killed;
        }

        private static bool InSwing(Enemy e, ElpisAttackData attack, float x, float y, float reach)
        {
            if (CombatCollision.Hittable(e) == false)
            {
                return false;
            }
            var dx = e.X - x;
            var dy = e.Y - y;
            var dist = (float)Math.Sqrt(dx * dx + dy * dy);
            if (dist - e.R > reach)
            {
                return false;
            }
            if (dist <= e.R)
            {
                return true;
            }
            var off = Math.Abs((float)Math.Atan2(dx, -dy));
            return off <= attack.Arc * DegreeToRadian * 0.5f;
        }

        public static void Fly(CombatContext context, Projectile pr, float dt)
        {
            if (pr.Candy)
            {
                WeaponMethodBounce.Fly(context, pr);
                return;
            }
            if (pr.Boomer > 0)
            {
                FlyBoomerang(context, pr, dt);
                return;
            }
            if (pr.WallBounce > 0)
            {
                var half = CombatContext.VisibleWidth * 0.5f - pr.R;
                var center = context.Field.CamX;
                if ((pr.X < center - half && pr.Vx < 0f) || (pr.X > center + half && pr.Vx > 0f))
                {
                    pr.Vx = -pr.Vx;
                    pr.BaseAngle = (float)Math.Atan2(pr.Vy, pr.Vx);
                    pr.WallBounce--;
                    if (pr.SplitCount > 0)
                    {
                        Split(context, pr);
                        return;
                    }
                }
            }
            if (pr.StraightenAt > 0f && pr.Traveled >= pr.StraightenAt)
            {
                pr.StraightenAt = 0f;
                pr.BendFrom = pr.BaseAngle;
                pr.BendTo = pr.StraightAngle;
                pr.BendAt = pr.Traveled;
                pr.BendT = 0f;
                pr.BendSeconds *= 0.25f;
            }
        }

        private static float Spread(ElpisAttackData attack, int step)
        {
            return (attack.Arc + attack.ArcPerStep * step) * DegreeToRadian * 0.5f;
        }

        private static void Aim(Projectile pr, float angle)
        {
            var speed = (float)Math.Sqrt(pr.Vx * pr.Vx + pr.Vy * pr.Vy);
            pr.BaseAngle = angle;
            pr.Speed = speed;
            pr.Vx = (float)Math.Cos(angle) * speed;
            pr.Vy = (float)Math.Sin(angle) * speed;
        }
    }
}
