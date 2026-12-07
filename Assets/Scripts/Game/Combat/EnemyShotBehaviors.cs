using System;
using System.Collections.Generic;

namespace Game.Combat
{
    public static class EnemyShotBehaviors
    {
        private const float Tau = 6.283185307f;

        private static readonly List<EnemyShot> _shootableList = new List<EnemyShot>(8);

        public static void Advance(CombatContext context, float dt, DamageSystem damageSystem)
        {
            _shootableList.Clear();
            var shots = context.EnemyShotList;
            var player = context.PlayerState;
            for(int i = 0; i < shots.Count; ++i)
            {
                var fs = shots[i];
                if (fs.Removed)
                {
                    continue;
                }

                fs.BehaviorAge += dt;
                Scripted(context, fs, dt);
                if (fs.Removed)
                {
                    continue;
                }
                if (fs.HitsLeft > 0)
                {
                    _shootableList.Add(fs);
                }

                switch (fs.Behavior)
                {
                    case EnemyShotBehaviorType.Split:
                        SplitTick(context, fs, dt);
                        break;
                    case EnemyShotBehaviorType.ZigZag:
                        ZigZag(fs);
                        break;
                    case EnemyShotBehaviorType.Accelerate:
                        Accelerate(fs, dt);
                        break;
                    case EnemyShotBehaviorType.ElectroMagneticPulse:
                        fs.Fuse -= dt;
                        if (fs.Fuse <= 0f)
                        {
                            Pulse(context, fs, player, damageSystem);
                        }
                        break;
                }
            }
        }

        public static bool ShootDown(CombatContext context, float px, float py, float pr)
        {
            for(int i = 0; i < _shootableList.Count; ++i)
            {
                var fs = _shootableList[i];
                if (fs.Removed || fs.Hits(px, py, pr) == false)
                {
                    continue;
                }
                fs.HitsLeft--;
                if (fs.HitsLeft <= 0)
                {
                    fs.Removed = true;
                }
                return true;
            }
            return false;
        }

        private static void Scripted(CombatContext context, EnemyShot fs, float dt)
        {
            if (fs.LaunchT >= 0f)
            {
                fs.LaunchT -= dt;
                if (fs.LaunchT < 0f)
                {
                    fs.Vx = fs.LaunchVx;
                    fs.Vy = fs.LaunchVy;
                    fs.BaseVx = fs.Vx;
                    fs.BaseVy = fs.Vy;
                }
            }

            if (float.IsNaN(fs.StopX) == false)
            {
                var dx = fs.StopX - fs.X;
                var dy = fs.StopY - fs.Y;
                var step = (float)Math.Sqrt(fs.Vx * fs.Vx + fs.Vy * fs.Vy) * dt;
                if (dx * dx + dy * dy <= step * step || dx * fs.Vx + dy * fs.Vy <= 0f)
                {
                    fs.X = fs.StopX;
                    fs.Y = fs.StopY;
                    fs.Vx = fs.Vy = 0f;
                    fs.StopX = fs.StopY = float.NaN;
                    fs.Fuse = fs.StopFuse;
                    fs.FuseStart = fs.StopFuse;
                }
            }

            if (fs.Behavior == EnemyShotBehaviorType.None && fs.BurstCount > 0 && fs.Fuse >= 0f
                && float.IsNaN(fs.StopX))
            {
                fs.Fuse -= dt;
                if (fs.Fuse < 0f)
                {
                    Burst(context, fs);
                    return;
                }
            }

            if (fs.BendT >= 0f)
            {
                fs.BendT -= dt;
                if (fs.BendT < 0f)
                {
                    var cos = (float)Math.Cos(fs.BendTurn);
                    var sin = (float)Math.Sin(fs.BendTurn);
                    var vx = fs.Vx;
                    fs.Vx = vx * cos - fs.Vy * sin;
                    fs.Vy = vx * sin + fs.Vy * cos;
                }
            }

            if (fs.OrbitSpeed > 0f)
            {
                Orbit(fs, dt);
            }

            if (fs.FadeSeconds > 0f && fs.Life < fs.FadeSeconds)
            {
                fs.R = fs.FadeRadius * Math.Max(0f, fs.Life) / fs.FadeSeconds;
            }
        }

        private static void Orbit(EnemyShot fs, float dt)
        {
            var age = fs.BehaviorAge;
            var radius = fs.OrbitSpeed * age;
            var angle = fs.OrbitAngle + fs.OrbitRate * age;
            var x = fs.OrbitX + (float)Math.Cos(angle) * radius;
            var y = fs.OrbitY + (float)Math.Sin(angle) * radius;
            if (dt > 0f)
            {
                fs.Vx = (x - fs.X) / dt;
                fs.Vy = (y - fs.Y) / dt;
            }
            fs.X = x;
            fs.Y = y;
        }

        private static void Burst(CombatContext context, EnemyShot fs)
        {
            fs.Removed = true;
            var start = (float)(Utility.RandomUtil.Value * Tau);
            for(int k = 0; k < fs.BurstCount; ++k)
            {
                var angle = start + Tau * k / fs.BurstCount;
                var shot = Spawn(context, fs, angle, fs.BurstSpeed, fs.BurstRadius, fs.BurstSprite);
                if (shot == null)
                {
                    break;
                }
                shot.Apostle = fs.Apostle;
                if (fs.BurstOrbitRate == 0f)
                {
                    continue;
                }
                shot.OrbitX = fs.X;
                shot.OrbitY = fs.Y;
                shot.OrbitAngle = angle;
                shot.OrbitSpeed = fs.BurstSpeed;
                shot.OrbitRate = Math.Cos(angle) < 0d ? fs.BurstOrbitRate : -fs.BurstOrbitRate;
            }
        }

        private static void SplitTick(CombatContext context, EnemyShot fs, float dt)
        {
            var timed = fs.Fuse >= 0f;
            if (timed)
            {
                fs.Fuse -= dt;
            }
            var reached = float.IsNaN(fs.TargetY) == false && fs.Y >= fs.TargetY;
            if (reached || (timed && fs.Fuse <= 0f))
            {
                Split(context, fs);
            }
        }

        private static void ZigZag(EnemyShot fs)
        {
            var length = (float)Math.Sqrt(fs.BaseVx * fs.BaseVx + fs.BaseVy * fs.BaseVy);
            if (length <= 0f)
            {
                return;
            }
            float lateral;
            if (fs.Smooth)
            {
                var phase = (float)Math.PI * fs.ZigZagRate;
                lateral = fs.ZigZagAmplitude * phase * (float)Math.Cos(phase * fs.BehaviorAge);
            }
            else
            {
                var turns = (int)Math.Floor(fs.BehaviorAge * fs.ZigZagRate + 0.5f);
                lateral = 2f * fs.ZigZagAmplitude * fs.ZigZagRate * (turns % 2 == 0 ? 1f : -1f);
            }
            fs.Vx = fs.BaseVx + fs.BaseVy / length * lateral;
            fs.Vy = fs.BaseVy - fs.BaseVx / length * lateral;
        }

        private static void Accelerate(EnemyShot fs, float dt)
        {
            var speed = (float)Math.Sqrt(fs.Vx * fs.Vx + fs.Vy * fs.Vy);
            if (speed <= 0f)
            {
                return;
            }
            var next = Math.Min(fs.SpeedMax, speed * (1f + fs.Acceleration * dt));
            fs.Vx *= next / speed;
            fs.Vy *= next / speed;
        }

        public static void Split(CombatContext context, EnemyShot fs)
        {
            fs.Removed = true;
            var n = fs.SplitCount;
            var ring = fs.SplitSpread >= Tau;
            var baseAngle = (float)Math.Atan2(fs.Vy, fs.Vx)
                + (ring ? (float)(Utility.RandomUtil.Value * Tau) : 0f);

            for(int k = 0; k < n; ++k)
            {
                var angle = ring
                    ? baseAngle + k / (float)n * Tau
                    : baseAngle + (n > 1 ? (k - (n - 1) * 0.5f) * (fs.SplitSpread / (n - 1)) : 0f);
                var shot = Spawn(context, fs, angle, fs.SplitSpeed, fs.SplitRadius, fs.SplitSprite);
                if (shot == null)
                {
                    break;
                }
                shot.Apostle = fs.Apostle;
            }

            CombatFx.Shake(context, CombatShakeType.EnemyShotBurst);
        }

        private static void Pulse(CombatContext context, EnemyShot fs, PlayerState player,
            DamageSystem damageSystem)
        {
            fs.Removed = true;
            var radius = fs.BlastRadius;
            CombatFx.Shake(context, CombatShakeType.EnemyPulse);
            if (context.Over)
            {
                return;
            }
            if (CombatCollision.TouchesElpis(context, fs.X, fs.Y, radius))
            {
                damageSystem.HitPlayerScaled(fs.DamageScale, fs.Boss || fs.Apostle);
            }
        }

        private static EnemyShot Spawn(CombatContext context, EnemyShot parent, float angle,
            float speed, float radius, EnemyShotSpriteType sprite)
        {
            if (context.EnemyShotList.Count > CombatContext.EnemyShotCap)
            {
                return null;
            }
            var shot = context.Pools.EnemyShots.Get();
            shot.DamageScale = parent.DamageScale;
            var cos = (float)Math.Cos(angle);
            var sin = (float)Math.Sin(angle);
            shot.X = parent.X;
            shot.Y = parent.Y;
            shot.Vx = cos * speed;
            shot.Vy = sin * speed;
            shot.R = radius;
            shot.Life = parent.Life + parent.BehaviorAge;
            EnemyShotSprites.Apply(shot, sprite);
            shot.ColorR = parent.ColorR;
            shot.ColorG = parent.ColorG;
            shot.ColorB = parent.ColorB;
            shot.FromBoss = parent.FromBoss;
            context.AddEnemyShot(shot);
            return shot;
        }
    }
}
