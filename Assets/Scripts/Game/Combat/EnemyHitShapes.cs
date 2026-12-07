using System;
using System.Collections.Generic;

namespace Game.Combat
{
    public static class EnemyHitShapes
    {
        private static readonly Dictionary<string, float[]> _keyShapeDict = new Dictionary<string, float[]>(16);

        private static readonly Dictionary<string, float> _keyReachDict = new Dictionary<string, float>(16);

        public static void Set(string prefabPath, float[] circles)
        {
            if (prefabPath == null || circles.Length < 3)
            {
                return;
            }
            var reach = 0f;
            for(int i = 0; i + 2 < circles.Length; i += 3)
            {
                var distance = (float)Math.Sqrt(circles[i] * circles[i] + circles[i + 1] * circles[i + 1]);
                reach = Math.Max(reach, distance + circles[i + 2]);
            }
            _keyShapeDict[prefabPath] = circles;
            _keyReachDict[prefabPath] = Math.Max(1f, reach);
        }

        public static float Reach(Enemy enemy)
        {
            return enemy.PrefabPath != null && _keyReachDict.TryGetValue(enemy.PrefabPath, out var reach)
                ? enemy.R * reach
                : enemy.R;
        }

        public static int Count(Enemy enemy)
        {
            return enemy.PrefabPath != null && _keyShapeDict.TryGetValue(enemy.PrefabPath, out var circles)
                ? circles.Length / 3
                : 1;
        }

        public static void Circle(Enemy enemy, int index, out float x, out float y, out float r)
        {
            if (enemy.PrefabPath == null || _keyShapeDict.TryGetValue(enemy.PrefabPath, out var circles) == false)
            {
                x = enemy.X;
                y = enemy.Y;
                r = enemy.R;
                return;
            }
            x = enemy.X + circles[index * 3] * enemy.R;
            y = enemy.Y + circles[index * 3 + 1] * enemy.R;
            r = circles[index * 3 + 2] * enemy.R;
        }

        public static bool Hits(Enemy enemy, float x, float y, float r)
        {
            var count = Count(enemy);
            for(int i = 0; i < count; ++i)
            {
                Circle(enemy, i, out var cx, out var cy, out var cr);
                if (CombatCollision.Circle(cx, cy, cr, x, y, r))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool HitsSegment(Enemy enemy, float ax, float ay, float bx, float by, float width)
        {
            var count = Count(enemy);
            for(int i = 0; i < count; ++i)
            {
                Circle(enemy, i, out var cx, out var cy, out var cr);
                if (CombatCollision.Segment(ax, ay, bx, by, width, cx, cy, cr))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
