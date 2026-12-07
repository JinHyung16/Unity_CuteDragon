using System;

namespace Game.Utility
{
    public static class ValueNoise
    {
        private static float Lattice(int seed, int index)
        {
            var h = (uint)(seed * 374761393 + index * 668265263);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return h / 2147483648f - 1f;
        }

        public static float Sample(int seed, float t)
        {
            var i = (int)Math.Floor(t);
            var f = t - i;
            var s = f * f * (3f - 2f * f);
            return Lattice(seed, i) * (1f - s) + Lattice(seed, i + 1) * s;
        }

        public static float Fbm(int seed, float t, int octaves, float persistence)
        {
            if (octaves <= 1)
            {
                return Sample(seed, t);
            }
            var sum = 0f;
            var amplitude = 1f;
            var total = 0f;
            var frequency = 1f;
            for(int i = 0; i < octaves; ++i)
            {
                sum += Sample(seed + i * 7919, t * frequency) * amplitude;
                total += amplitude;
                amplitude *= persistence;
                frequency *= 2f;
            }
            return total > 0f ? sum / total : 0f;
        }
    }
}
