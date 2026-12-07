using System;
using System.Collections.Generic;
using Game.System;
using Game.Core;

namespace Game.Combat
{
    public static class DeployWeapons
    {
        public const float FlyOff = 0f;

        public static Projectile AddAllyShot(CombatContext context, float x, float y, float angle, float speed,
            float dmg, float life, float radius, string src,
            int pierce = 0, bool explosive = false, bool side = true, bool drone = true,
            float weaveFrequency = 0f, float weaveAmplitude = 0f, float weavePhase = 0f,
            float critChance = 0f, float critMultiplier = 1f, float accel = 0f)
        {
            var crit = false;
            if (critChance > 0f && context.Rand01() < critChance)
            {
                dmg *= critMultiplier;
                crit = true;
            }

            var _p1 = context.Pools.Projectiles.Get();
            _p1.X = x;
            _p1.Y = y;
            _p1.Vx = (float)Math.Cos(angle) * speed;
            _p1.Vy = (float)Math.Sin(angle) * speed;
            _p1.BaseAngle = angle;
            _p1.Speed = speed;
            _p1.Accel = accel;
            _p1.WeaveFrequency = weaveFrequency;
            _p1.WeaveAmplitude = weaveAmplitude;
            _p1.WeavePhase = weavePhase;
            _p1.Dmg = dmg;
            _p1.Pierce = pierce;
            _p1.Life = life;
            _p1.R = radius;
            _p1.Side = side;
            _p1.Crit = crit;
            _p1.Explosive = explosive;
            _p1.Drone = drone;
            _p1.Src = src;
            _p1.HitSet = context.Pools.GetHitSet();
            _p1.Main = ElpisAttack.IsMainShot(src);
            context.AddProjectile(_p1);
            return _p1;
        }
    }
}
