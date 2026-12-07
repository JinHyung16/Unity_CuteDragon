using System;
using Game.Core;

namespace Game.Combat
{
    public static class CombatCollision
    {
        public static float ElpisRadius(CombatContext context)
        {
            return GameRoot.Instance.CombatConfigDataContainer.Data.ChartPlayerContactRadius * context.PlayerState.BodyScale;
        }

        public static bool Circle(float ax, float ay, float ar, float bx, float by, float br)
        {
            var dx = ax - bx;
            var dy = ay - by;
            var reach = ar + br;
            return dx * dx + dy * dy < reach * reach;
        }

        public static bool Band(float originX, float originY, float directionX, float directionY,
            float length, float width, float x, float y, float r)
        {
            var rx = x - originX;
            var ry = y - originY;
            var along = rx * directionX + ry * directionY;
            if (along < 0f || along > length)
            {
                return false;
            }
            return Math.Abs(rx * directionY - ry * directionX) < width * 0.5f + r;
        }

        public static bool Ring(float centerX, float centerY, float radius, float width, float x, float y, float r)
        {
            var dx = x - centerX;
            var dy = y - centerY;
            var distance = (float)Math.Sqrt(dx * dx + dy * dy);
            return Math.Abs(distance - radius) < width * 0.5f + r;
        }

        public static bool Column(float centerX, float width, float x, float r)
        {
            return Math.Abs(x - centerX) < width * 0.5f + r;
        }

        public static bool Segment(float ax, float ay, float bx, float by, float width, float x, float y, float r)
        {
            var sx = bx - ax;
            var sy = by - ay;
            var lengthSquared = sx * sx + sy * sy;
            var k = lengthSquared > 0f ? ((x - ax) * sx + (y - ay) * sy) / lengthSquared : 0f;
            k = k < 0f ? 0f : k > 1f ? 1f : k;
            var dx = x - (ax + sx * k);
            var dy = y - (ay + sy * k);
            var reach = width * 0.5f + r;
            return dx * dx + dy * dy < reach * reach;
        }

        public static bool Fan(float originX, float originY, double facing, double halfAngle, float range,
            float x, float y, float r)
        {
            var dx = x - originX;
            var dy = y - originY;
            var reach = range + r;
            if (dx * dx + dy * dy >= reach * reach)
            {
                return false;
            }
            var difference = Math.Atan2(dy, dx) - facing;
            while (difference > Math.PI)
            {
                difference -= Math.PI * 2d;
            }
            while (difference < -Math.PI)
            {
                difference += Math.PI * 2d;
            }
            return Math.Abs(difference) < halfAngle;
        }

        public static bool TouchesElpis(CombatContext context, float x, float y, float r)
        {
            var elpis = context.PlayerState;
            return Circle(elpis.X, elpis.Y, ElpisRadius(context), x, y, r);
        }

        public static bool ElpisInSegment(CombatContext context, float ax, float ay, float bx, float by, float width)
        {
            var elpis = context.PlayerState;
            return Segment(ax, ay, bx, by, width, elpis.X, elpis.Y, ElpisRadius(context));
        }

        public static bool Hittable(Enemy enemy)
        {
            return enemy.Dead == false && enemy.Invuln == false;
        }

        public static bool Protected(EnemyShot shot)
        {
            return shot.Boss || shot.Apostle;
        }

        private static bool AnyShotCircle(EnemyShot shot, int kind, float a, float b, float c, float d,
            float e, float f, double g, double h)
        {
            var count = shot.CircleCount;
            for(int i = 0; i < count; ++i)
            {
                shot.CircleAt(i, out var x, out var y, out var r);
                var hit = kind == 0
                    ? Band(a, b, c, d, e, f, x, y, r)
                    : kind == 1
                        ? Fan(a, b, g, h, e, x, y, r)
                        : Math.Abs(x - a) <= c + r && Math.Abs(y - b) <= d + r;
                if (hit)
                {
                    return true;
                }
            }
            return false;
        }

        public static int EraseShots(CombatContext context, float x, float y, float radius, bool ultimate)
        {
            var shots = context.EnemyShotList;
            var erased = 0;
            for(int i = 0; i < shots.Count; ++i)
            {
                var shot = shots[i];
                if (shot.Removed || (ultimate == false && Protected(shot)))
                {
                    continue;
                }
                if (shot.Hits(x, y, radius))
                {
                    shot.Removed = true;
                    erased++;
                }
            }
            return erased;
        }

        public static int EraseShotsInBand(CombatContext context, float originX, float originY,
            float directionX, float directionY, float length, float width, bool ultimate)
        {
            var shots = context.EnemyShotList;
            var erased = 0;
            for(int i = 0; i < shots.Count; ++i)
            {
                var shot = shots[i];
                if (shot.Removed || (ultimate == false && Protected(shot)))
                {
                    continue;
                }
                if (AnyShotCircle(shot, 0, originX, originY, directionX, directionY, length, width, 0d, 0d))
                {
                    shot.Removed = true;
                    erased++;
                }
            }
            return erased;
        }

        public static int EraseShotsInFan(CombatContext context, float originX, float originY,
            double facing, double halfAngle, float range, bool ultimate)
        {
            var shots = context.EnemyShotList;
            var erased = 0;
            for(int i = 0; i < shots.Count; ++i)
            {
                var shot = shots[i];
                if (shot.Removed || (ultimate == false && Protected(shot)))
                {
                    continue;
                }
                if (AnyShotCircle(shot, 1, originX, originY, 0f, 0f, range, 0f, facing, halfAngle))
                {
                    shot.Removed = true;
                    erased++;
                }
            }
            return erased;
        }

        public static int EraseShotsInBox(CombatContext context, float centerX, float centerY,
            float halfWidth, float halfHeight, bool ultimate)
        {
            var shots = context.EnemyShotList;
            var erased = 0;
            for(int i = 0; i < shots.Count; ++i)
            {
                var shot = shots[i];
                if (shot.Removed || (ultimate == false && Protected(shot)))
                {
                    continue;
                }
                if (AnyShotCircle(shot, 2, centerX, centerY, halfWidth, halfHeight, 0f, 0f, 0d, 0d))
                {
                    shot.Removed = true;
                    erased++;
                }
            }
            return erased;
        }

        public static void EraseAllShots(CombatContext context)
        {
            var shots = context.EnemyShotList;
            for(int i = 0; i < shots.Count; ++i)
            {
                shots[i].Removed = true;
            }
        }
    }
}
