using System;
using Game.Core;
using Game.DataLoader;

namespace Game.Combat
{
    public static class ElpisAttack
    {
        private const float DegreeToRadian = (float)(Math.PI / 180.0);

        private const float BeamOverlap = 1.1f;

        public static string MainShotSource => Localization.GetString(LocalKey.WeaponName_BasicAttack);

        public static bool IsMainShot(string src)
        {
            return src == MainShotSource;
        }

        public static ElpisAttackData Of(ElpisData elpis)
        {
            return GameRoot.Instance.ElpisAttackDataContainer.GetElpis(elpis.Id);
        }

        public static ElpisAttackData Of(CombatContext context)
        {
            return Of(GameManager.Instance.ElpisMgr.Equipped);
        }

        public static int Step(CombatContext context)
        {
            return CombatAugments.StageOf(context, AugmentKindType.MainGun);
        }

        public static ElpisAttackData SubOf(CombatContext context, string src, out int step)
        {
            var subs = context.SubList;
            for(int i = 0; i < subs.Count; ++i)
            {
                if (subs[i].Source == src)
                {
                    step = context.SquadStats.PulseArray[subs[i].SideIndex];
                    return subs[i].Attack;
                }
            }
            step = 0;
            return null;
        }

        public static ElpisAttackData OfSource(CombatContext context, string src, out int step)
        {
            var sub = SubOf(context, src, out step);
            if (sub != null)
            {
                return sub;
            }
            step = Step(context);
            return Of(context);
        }

        public static double BaseDamagePerSecond(double firepower)
        {
            return firepower * GameRoot.Instance.ElpisStatConfigDataContainer.Data.DamagePerFirepower;
        }

        public static double FirepowerOfAttack(double attack)
        {
            return attack / BaseShotDamage(1.0);
        }

        public static double BaseShotDamage(double firepower)
        {
            return BaseDamagePerSecond(firepower) / GameRoot.Instance.ElpisStatConfigDataContainer.Data.BaseShotsPerSecond;
        }

        public static double FireInterval(ElpisAttackData attack, int step)
        {
            return attack.FireInterval + attack.FireIntervalPerStep * step;
        }

        public static double ShotDamage(ElpisAttackData attack, double firepower, int step)
        {
            var damagePerFirepower = GameRoot.Instance.ElpisStatConfigDataContainer.Data.DamagePerFirepower;
            return firepower * damagePerFirepower * FireInterval(attack, step) / (attack.ShotCount * attack.BurstCount);
        }

        public static float ExplosionRadius(ElpisAttackData attack, int step)
        {
            return attack.ExplosionRadius + attack.ExplosionRadiusPerStep * step;
        }

        public static double ShotShare(ElpisAttackData attack, int lines, int bursts)
        {
            var baseShots = Math.Max(1, attack.ShotCount) * Math.Max(1, attack.BurstCount);
            var shots = lines * bursts;
            if (shots <= baseShots)
            {
                return 1d;
            }
            var ratio = GameRoot.Instance.ElpisConfigDataContainer.Data.ExtraLineDamageRatio;
            return (baseShots + (shots - baseShots) * ratio) / shots;
        }

        public static int BurstOf(ElpisAttackData attack, int step)
        {
            return Math.Max(1, attack.BurstCount + attack.BurstCountPerStep * step);
        }

        public static int BounceOf(ElpisAttackData attack, int step)
        {
            return attack.BounceCount + attack.BounceCountPerStep * step;
        }

        public static bool Bounce(CombatContext context, Projectile pr)
        {
            var range = GameRoot.Instance.ElpisConfigDataContainer.Data.BounceSearchRange;
            var next = SkillTargets.Nearest(context, pr.X, pr.Y, range, pr.HitSet);
            if (next == null)
            {
                return false;
            }
            var speed = (float)Math.Sqrt(pr.Vx * pr.Vx + pr.Vy * pr.Vy);
            var angle = (float)Math.Atan2(next.Y - pr.Y, next.X - pr.X);
            pr.BaseAngle = angle;
            pr.Vx = (float)Math.Cos(angle) * speed;
            pr.Vy = (float)Math.Sin(angle) * speed;
            return true;
        }

        public static bool Rebound(CombatContext context, Projectile pr, Enemy hit = null)
        {
            if (pr.Candy)
            {
                return WeaponMethodBounce.Rebound(context, pr, hit);
            }
            if (pr.Boomer == 1)
            {
                ElpisShots.TurnBack(pr);
                return true;
            }
            if (pr.Bounce <= 0 || Bounce(context, pr) == false)
            {
                return false;
            }
            pr.Bounce--;
            return true;
        }

        public static void Explode(CombatContext context, DamageSystem damage, Projectile pr, int exceptId)
        {
            var s = context.Stats;
            CombatFx.AddPop(context, Of(context).ImpactPath, pr.X, pr.Y, (float)s.SplashRadius, pr.BaseAngle);
            damage.DoSplash(pr.X, pr.Y, (float)s.SplashRadius, (float)(pr.Dmg * s.SplashFraction), exceptId, pr.Src,
                false, true);
        }

        public static float SubScale(bool sub)
        {
            return sub ? GameRoot.Instance.ElpisConfigDataContainer.Data.SubProjectileScale : 1f;
        }

        public static void Dress(Projectile pr, ElpisAttackData attack, bool sub = false)
        {
            Dress(pr, attack.ProjectilePath, sub);
        }

        public static void Dress(Projectile pr, string spritePath, bool sub = false)
        {
            pr.SpritePath = spritePath;
            pr.Length = GameRoot.Instance.ElpisConfigDataContainer.Data.ProjectileLength * SubScale(sub);
            var sprite = SpriteLoaders.Instance.Get(spritePath);
            pr.WidthScale = sprite == null ? 1f : sprite.rect.width / sprite.rect.height;
        }

        public static int Zone(ElpisAttackData attack, int step)
        {
            if (attack.PulseZoneStep3 > 0 && step >= attack.PulseZoneStep3)
            {
                return 3;
            }
            if (attack.PulseZoneStep2 > 0 && step >= attack.PulseZoneStep2)
            {
                return 2;
            }
            return attack.PulseZoneStep1 > 0 && step >= attack.PulseZoneStep1 ? 1 : 0;
        }

        public static int PairOf(ElpisAttackData attack, int zone)
        {
            return zone == 1 ? attack.PairCount1 : zone == 2 ? attack.PairCount2 : zone == 3 ? attack.PairCount3 : 0;
        }

        public static int FrontOf(ElpisAttackData attack, int zone)
        {
            return zone == 1 ? attack.FrontCount1 : zone == 2 ? attack.FrontCount2 : zone == 3 ? attack.FrontCount3 : 0;
        }

        public static float LayerRatioOf(ElpisAttackData attack, int zone)
        {
            return (float)(zone == 1 ? attack.LayerSpeedRatio1 : zone == 2 ? attack.LayerSpeedRatio2 : zone == 3 ? attack.LayerSpeedRatio3 : 0d);
        }

        public static int SplitOf(ElpisAttackData attack, int zone)
        {
            return zone == 1 ? attack.SplitCount1 : zone == 2 ? attack.SplitCount2 : zone == 3 ? attack.SplitCount3 : 0;
        }

        public static int PatternLines(ElpisAttackData attack, int step, int fallback)
        {
            var zone = Zone(attack, step);
            if (zone == 0)
            {
                return fallback;
            }
            var pair = PairOf(attack, zone);
            var front = FrontOf(attack, zone);
            if (attack.ProjectileType == ProjectileType.Sweep)
            {
                var layers = LayerRatioOf(attack, zone) > 0f ? 2 : 1;
                return layers * (Math.Max(1, attack.ShotCount) + pair) + front;
            }
            if (attack.ProjectileType == ProjectileType.WallBounce)
            {
                return pair * 2 + front;
            }
            return fallback;
        }

        public static WeaponFireRequest Request(ElpisAttackData attack, int step, bool sub = false)
        {
            var req = new WeaponFireRequest();
            req.Count = PatternLines(attack, step, attack.ShotCount + attack.ShotCountPerStep * step);
            req.Speed = attack.ShotSpeed;
            req.Radius = GameRoot.Instance.ElpisConfigDataContainer.Data.ProjectileRadius * SubScale(sub);
            req.Arc = (attack.ProjectileType == ProjectileType.Scatter ? attack.ScatterArc : attack.Arc + attack.ArcPerStep * step) * DegreeToRadian;
            req.PierceCount = attack.PierceCount + attack.PierceCountPerStep * step;
            req.Explosive = ExplosionRadius(attack, step) > 0f;
            req.EraseEnemyShot = attack.EraseEnemyShot;
            req.PierceMode = WeaponPierceType.Single;
            if (attack.ProjectileType == ProjectileType.Beam)
            {
                req.Duration = Math.Max(attack.BeamSeconds + attack.BeamSecondsPerStep * step, (float)FireInterval(attack, step) * BeamOverlap);
                req.Targets = req.PierceCount + 1;
                req.FollowSeconds = attack.BeamFollowSeconds;
            }
            req.ColumnStagger = GameRoot.Instance.ElpisConfigDataContainer.Data.ProjectileColumnOffset;
            if (attack.LineGap > 0f)
            {
                req.ColumnLayout = true;
                req.ColumnGap = attack.LineGap;
            }
            else if (req.Arc > 0f)
            {
                req.FanLayout = true;
                req.FanSpread = req.Arc;
            }
            return req;
        }
    }
}
