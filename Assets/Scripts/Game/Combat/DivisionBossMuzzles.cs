using System;

namespace Game.Combat
{
    public static class DivisionBossMuzzles
    {
        public const float SpriteWidthMultiplier = 2.75f;

        public static void ToWorld(Enemy enemy, float nx, float ny, out float x, out float y)
        {
            var span = enemy.R * SpriteWidthMultiplier;
            var ex = ny * span;
            var ey = -nx * span;
            var cos = (float)Math.Cos(enemy.Angle);
            var sin = (float)Math.Sin(enemy.Angle);
            x = enemy.X + ex * cos - ey * sin;
            y = enemy.Y + ex * sin + ey * cos;
        }
    }
}
