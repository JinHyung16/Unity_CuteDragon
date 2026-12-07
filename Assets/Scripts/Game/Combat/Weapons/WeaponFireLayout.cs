using System;
using System.Collections.Generic;

namespace Game.Combat
{
    public struct FireLayoutInput
    {
        public float X;
        public float Y;
        public float Angle;
        public int Count;
        public float SpreadAngle;
        public int BarrelPairs;
        public float BarrelGap;
        public float BarrelStep;
        public float BarrelPhaseStep;
        public MethodOriginType OriginMode;
        public float OriginSpread;
        public float OriginInset;
        public float OriginConvergeDistance;
    }

    public struct FireSlot
    {
        public float X;
        public float Y;
        public float Angle;
        public float LanePhase;
    }

    public static class WeaponFireLayout
    {
        public static void Build(in FireLayoutInput input, List<FireSlot> slots)
        {
            slots.Clear();
            if (input.BarrelGap > 0f)
            {
                BuildBarrels(input, slots);
                return;
            }
            BuildFan(input, slots);
        }

        private static void BuildBarrels(in FireLayoutInput input, List<FireSlot> slots)
        {
            var pairs = input.BarrelPairs > 0 ? input.BarrelPairs : 1;
            var nx = -(float)Math.Sin(input.Angle);
            var ny = (float)Math.Cos(input.Angle);
            var slotCount = pairs * 2;
            for(int i = 0; i < pairs; ++i)
            {
                for(int j = -1; j <= 1; j += 2)
                {
                    var off = WeaponCalculator.BarrelOffset(input.BarrelGap, input.BarrelStep, i, j);
                    var slot = j < 0 ? pairs - 1 - i : pairs + i;
                    var a = input.SpreadAngle > 0f
                        ? WeaponCalculator.FanAngle(input.Angle, slot, slotCount, input.SpreadAngle)
                        : input.Angle;
                    slots.Add(new FireSlot
                    {
                        X = input.X + nx * off,
                        Y = input.Y + ny * off,
                        Angle = a,
                        LanePhase = slot * input.BarrelPhaseStep,
                    });
                }
            }
        }

        private static void BuildFan(in FireLayoutInput input, List<FireSlot> slots)
        {
            var converge = input.OriginConvergeDistance > 0f;
            var cx = input.X + (float)Math.Cos(input.Angle) * input.OriginConvergeDistance;
            var cy = input.Y + (float)Math.Sin(input.Angle) * input.OriginConvergeDistance;

            for(int i = 0; i < input.Count; ++i)
            {
                Origin(input, i, out var x, out var y);
                var a = converge
                    ? (float)Math.Atan2(cy - y, cx - x)
                    : (input.SpreadAngle > 0f
                        ? WeaponCalculator.FanAngle(input.Angle, i, input.Count, input.SpreadAngle)
                        : input.Angle);
                slots.Add(new FireSlot
                {
                    X = x,
                    Y = y,
                    Angle = a,
                    LanePhase = i * input.BarrelPhaseStep,
                });
            }
        }

        private static void Origin(in FireLayoutInput input, int index, out float x, out float y)
        {
            x = input.X;
            y = input.Y;
            if (input.OriginSpread <= 0f || input.Count <= 0)
            {
                return;
            }
            var rack = input.OriginMode == MethodOriginType.Rack;
            var offscreen = input.OriginMode == MethodOriginType.Offscreen;
            if (rack == false && offscreen == false)
            {
                return;
            }
            var t = input.Count > 1 ? index / (float)(input.Count - 1) - 0.5f : 0f;
            var nx = -(float)Math.Sin(input.Angle);
            var ny = (float)Math.Cos(input.Angle);
            x += nx * input.OriginSpread * t;
            y += ny * input.OriginSpread * t;
            if (offscreen && input.OriginInset > 0f)
            {
                x -= (float)Math.Cos(input.Angle) * input.OriginInset;
                y -= (float)Math.Sin(input.Angle) * input.OriginInset;
            }
        }

        public static float AimAngle(float srcX, float srcY, float targetX, float targetY,
            float targetVx, float targetVy, float leadSeconds)
        {
            var tx = targetX;
            var ty = targetY;
            if (leadSeconds > 0f)
            {
                tx += targetVx * leadSeconds;
                ty += targetVy * leadSeconds;
            }
            return (float)Math.Atan2(ty - srcY, tx - srcX);
        }
    }
}
