using UnityEngine;
using Game.DataLoader;
namespace Game.Utility
{
    public static class Tween
    {
        public static float Ease(float t, EaseType ease)
        {
            switch (ease)
            {
                case EaseType.InQuad:
                    return t * t;
                case EaseType.OutQuad:
                    return 1f - (1f - t) * (1f - t);
                case EaseType.InOutQuad:
                    return t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) * 0.5f;
                case EaseType.OutCubic:
                    return 1f - Mathf.Pow(1f - t, 3f);
                case EaseType.InOutCubic:
                    return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;
                case EaseType.OutCardFlip:

                    return 1f - Mathf.Pow(1f - t, 2.2f);
                case EaseType.Ease:
                    return CubicBezier(0.25f, 0.1f, 0.25f, 1f, t);
                case EaseType.EaseIn:
                    return CubicBezier(0.42f, 0f, 1f, 1f, t);
                case EaseType.EaseOut:
                    return CubicBezier(0f, 0f, 0.58f, 1f, t);
                case EaseType.EaseInOut:
                    return CubicBezier(0.42f, 0f, 0.58f, 1f, t);
                case EaseType.Standard:
                    return CubicBezier(0.4f, 0f, 0.2f, 1f, t);
                case EaseType.Glide:
                    return CubicBezier(0.34f, 0.12f, 0.2f, 1f, t);
                case EaseType.InOutSine:
                    return -(Mathf.Cos(Mathf.PI * t) - 1f) * 0.5f;
                case EaseType.OutBack:
                    return 1f + 2.70158f * Mathf.Pow(t - 1f, 3f) + 1.70158f * Mathf.Pow(t - 1f, 2f);
                case EaseType.Step:
                    return t >= 1f ? 1f : 0f;
                default:
                    return t;
            }
        }

        public static float CubicBezier(float x1, float y1, float x2, float y2, float t)
        {
            if (t <= 0f)
            {
                return 0f;
            }
            if (t >= 1f)
            {
                return 1f;
            }
            return Bezier(y1, y2, SolveForX(x1, x2, t));
        }

        private static float Bezier(float p1, float p2, float u)
        {
            var v = 1f - u;
            return 3f * v * v * u * p1 + 3f * v * u * u * p2 + u * u * u;
        }

        private static float Slope(float p1, float p2, float u)
        {
            var v = 1f - u;
            return 3f * v * v * p1 + 6f * v * u * (p2 - p1) + 3f * u * u * (1f - p2);
        }

        private static float SolveForX(float x1, float x2, float t)
        {
            var u = t;
            for(int i = 0; i < 4; ++i)
            {
                var slope = Slope(x1, x2, u);
                if (Mathf.Abs(slope) < 1e-5f)
                {
                    break;
                }
                u -= (Bezier(x1, x2, u) - t) / slope;
                u = Mathf.Clamp01(u);
            }

            var low = 0f;
            var high = 1f;
            for(int i = 0; i < 12 && Mathf.Abs(Bezier(x1, x2, u) - t) > 1e-4f; ++i)
            {
                if (Bezier(x1, x2, u) < t)
                {
                    low = u;
                }
                else
                {
                    high = u;
                }
                u = (low + high) * 0.5f;
            }
            return u;
        }
    }
}
