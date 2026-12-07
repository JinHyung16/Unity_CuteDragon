using System.Collections.Generic;

namespace Game.Combat
{
    public sealed class EnemyShotHitShape
    {
        public readonly float[] X;
        public readonly float[] Y;
        public readonly float[] R;

        public EnemyShotHitShape(params float[] xyr)
        {
            var count = xyr.Length / 3;
            X = new float[count];
            Y = new float[count];
            R = new float[count];
            for(int i = 0; i < count; ++i)
            {
                X[i] = xyr[i * 3];
                Y[i] = xyr[i * 3 + 1];
                R[i] = xyr[i * 3 + 2];
            }
        }

        public int Count => X.Length;
    }

    public static class EnemyShotHitShapes
    {
        private static readonly EnemyShotHitShape Clover = new EnemyShotHitShape(
            -0.36f, 0f, 0.28f,
            0.36f, 0f, 0.28f,
            0f, 0.36f, 0.28f,
            0f, -0.36f, 0.28f);

        private static readonly EnemyShotHitShape Thorn = new EnemyShotHitShape(
            0f, 0.5f, 0.15f,
            0f, 0.22f, 0.2f);

        private static readonly EnemyShotHitShape Crescent = new EnemyShotHitShape(
            -0.62f, 0f, 0.11f,
            -0.35f, -0.30f, 0.15f,
            0f, -0.40f, 0.17f,
            0.35f, -0.30f, 0.15f,
            0.62f, 0f, 0.11f);

        private static readonly Dictionary<string, EnemyShotHitShape> ByArt = new Dictionary<string, EnemyShotHitShape>
        {
            { "Weapons/enemy_shot_red_clover", Clover },
            { "Weapons/enemy_shot_Thorn", Thorn },
            { "Weapons/enemy_shot_red_wave", Crescent },
        };

        public static EnemyShotHitShape For(string artPath)
        {
            if (string.IsNullOrEmpty(artPath))
            {
                return null;
            }
            ByArt.TryGetValue(artPath, out var shape);
            return shape;
        }
    }
}
