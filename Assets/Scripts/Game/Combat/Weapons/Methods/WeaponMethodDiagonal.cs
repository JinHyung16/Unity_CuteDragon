using System;
using Game.Core;

namespace Game.Combat
{
    public class WeaponMethodDiagonal : IWeaponMethod
    {
        void IWeaponMethod.Setup(CombatContext context)
        {
        }

        void IWeaponMethod.Fire(CombatContext context, DamageSystem damage, WeaponFireRequest req)
        {
            if (context.Over)
            {
                return;
            }

            var row = GameRoot.Instance.WeaponMethodDiagonalDataContainer.Get(req.MethodPath);
            var n = Math.Max(1, req.Count > 0 ? req.Count : row.Count);
            var spread = req.FanLayout ? req.FanSpread : row.Arc;
            var speed = req.Speed > 0f ? req.Speed : row.Speed;
            var radius = (req.Radius > 0f ? req.Radius : row.Radius) * (req.SizeScale > 0f ? req.SizeScale : 1f);
            for(int i = 0; i < n; ++i)
            {
                var to = n > 1 ? WeaponCalculator.FanAngle(req.Angle, i, n, spread) : req.Angle;
                var shot = req.Skill != null
                    ? SkillTriggers.Shoot(context, req, SkillTriggers.Begin(req), req.X, req.Y, req.Angle, speed, req.Dmg,
                        DeployWeapons.FlyOff, radius)
                    : DeployWeapons.AddAllyShot(context, req.X, req.Y, req.Angle, speed, req.Dmg, DeployWeapons.FlyOff, radius,
                        req.Source, req.PierceCount, req.Explosive, req.Side, req.Drone, 0f, 0f, 0f,
                        req.CritChance, req.CritMultiplier, 0f);
                Bend(shot, req.Angle, to, row);
            }
        }

        void IWeaponMethod.Tick(CombatContext context, DamageSystem damage, float dt)
        {
        }

        public static void Bend(CombatContext context, int firstShot, float turn, string methodPath)
        {
            var row = GameRoot.Instance.WeaponMethodDiagonalDataContainer.Get(methodPath);
            var list = context.ProjectileList;
            for(int i = firstShot; i < list.Count; ++i)
            {
                Bend(list[i], list[i].BaseAngle, list[i].BaseAngle + turn, row);
            }
        }

        private static void Bend(Projectile shot, float from, float to, DataLoader.WeaponMethodDiagonalData row)
        {
            shot.BendAt = row.StraightDistance;
            shot.BendSeconds = row.TurnSeconds;
            shot.BendFrom = from;
            shot.BendTo = to;
            shot.BendT = 0f;
            shot.BendOut = true;
        }
    }
}
