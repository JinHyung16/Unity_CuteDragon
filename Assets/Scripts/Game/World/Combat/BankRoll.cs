using UnityEngine;

namespace Game.World
{
    public static class BankRoll
    {
        public static void Decompose(float a, float b, float c, float d,
            out float outerDegrees, out float scaleX, out float scaleY, out float innerDegrees)
        {
            var p = a * a + b * b;
            var q = a * c + b * d;
            var r = c * c + d * d;

            var half = (p + r) * 0.5f;
            var diff = (p - r) * 0.5f;
            var radius = Mathf.Sqrt(diff * diff + q * q);

            var phi = 0.5f * Mathf.Atan2(2f * q, p - r);
            var cos = Mathf.Cos(phi);
            var sin = Mathf.Sin(phi);

            scaleX = Mathf.Sqrt(Mathf.Max(0f, half + radius));
            scaleY = Mathf.Sqrt(Mathf.Max(0f, half - radius));

            var ux = a * cos + c * sin;
            var uy = b * cos + d * sin;
            outerDegrees = Mathf.Atan2(uy, ux) * Mathf.Rad2Deg;
            innerDegrees = -phi * Mathf.Rad2Deg;
        }

        public static void Enemy(float bank, float squeeze, float shear,
            out float outerDegrees, out float scaleX, out float scaleY, out float innerDegrees)
        {
            Decompose(1f - squeeze * Mathf.Abs(bank), -shear * bank, 0f, 1f,
                out outerDegrees, out scaleX, out scaleY, out innerDegrees);
        }

        public static void Ship(float bank, float squeeze, float shear,
            out float outerDegrees, out float scaleX, out float scaleY, out float innerDegrees)
        {
            Decompose(1f, 0f, shear * bank, 1f - squeeze * Mathf.Abs(bank),
                out outerDegrees, out scaleX, out scaleY, out innerDegrees);
        }
    }
}
