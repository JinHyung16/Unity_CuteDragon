using System;
using Game.ActionScript;
using Game.ActionScript.Move;

namespace Game.Combat
{
    public struct MoveResult
    {
        public float X;
        public float Y;
        public float Vx;
        public float Vy;
        public float RadiusMultiplier;
    }

    public static class MoveEvaluator
    {
        public static void Advance(in MoveMotion m, float age, float baseAngle,
            float originX, float originY, int noiseSeed, out MoveResult result)
        {
            result = new MoveResult();
            result.RadiusMultiplier = 1f;
            var t = age;

            if (PathTag.TryAdvance(in m, t, originX, originY, ref result))
            {
                ScaleTag.Apply(in m, t, ref result);
                return;
            }

            var travel = new MoveTravel();

            if (SpiralTag.TryAdvance(in m, t, ref travel) == false
                && TurnTag.TryAdvance(in m, t, ref travel) == false
                && OrbitTag.TryAdvance(in m, t, ref travel) == false
                && WaypointTag.TryAdvance(in m, t, ref travel) == false)
            {
                LinearTag.Advance(in m, t, ref travel);
            }

            SineTag.Advance(in m, t, ref travel);
            SpringTag.Advance(in m, t, ref travel);
            NoiseTag.Advance(in m, t, noiseSeed, ref travel);

            EnvelopeTag.Apply(in m, t, ref travel);

            var lateral = travel.Lateral + travel.Wobble;
            var lateralRate = travel.LateralRate + travel.WobbleRate;

            var cos = (float)Math.Cos(baseAngle);
            var sin = (float)Math.Sin(baseAngle);
            result.X = originX + travel.Forward * cos - lateral * sin;
            result.Y = originY + travel.Forward * sin + lateral * cos;
            result.Vx = travel.ForwardRate * cos - lateralRate * sin;
            result.Vy = travel.ForwardRate * sin + lateralRate * cos;

            GravityTag.Apply(in m, t, ref result);
            ScaleTag.Apply(in m, t, ref result);
        }
    }
}
