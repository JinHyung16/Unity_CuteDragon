using System;
using UnityEngine;

namespace Game.Combat
{
    public static class WeaponCalculator
    {
        public const float Pi = (float)Math.PI;
        public const float Tau = (float)(Math.PI * 2.0);

        public static float FanAngle(float baseAngle, int index, int count, float arc)
        {
            if (count <= 1)
            {
                return baseAngle;
            }
            return baseAngle + (index - (count - 1) / 2f) * (arc / (count - 1));
        }

        public static float StepAngle(float baseAngle, int index, int count, float step)
        {
            if (count <= 1)
            {
                return baseAngle;
            }
            return baseAngle + (index - (count - 1) / 2f) * step;
        }

        public static float RadialAngle(float baseAngle, int index, int count)
        {
            if (count <= 0)
            {
                return baseAngle;
            }
            return baseAngle + index / (float)count * Tau;
        }

        public static float FullCircleAngle(float rand01)
        {
            return rand01 * Tau;
        }

        public static float Jitter(float rand01, float span)
        {
            return (rand01 - 0.5f) * span;
        }

        public static float SweepAngle(float baseAngle, float t, float arc, float speed)
        {
            if (speed == 0f)
            {
                return baseAngle;
            }
            if (arc > 0f)
            {
                return baseAngle + (float)Math.Sin(t * speed) * arc;
            }
            return baseAngle + t * speed;
        }

        public static float BarrelOffset(float gap, float step, int index, int side)
        {
            return (gap + index * step) * side;
        }

        public static float ColumnGap(float gap, float spanMax, int count)
        {
            if (spanMax <= 0f || count <= 1)
            {
                return gap;
            }
            var limit = spanMax / (count - 1);
            return gap < limit ? gap : limit;
        }

        public static float ColumnOffset(float columnGap, int index, int count)
        {
            return (index - (count - 1) / 2f) * columnGap;
        }

        public static float ColumnBackset(float stagger, int index, int count)
        {
            return ColumnDistance(index, count) * stagger;
        }

        public static int ColumnTier(int tierMax, int index, int count)
        {
            if (tierMax <= 2)
            {
                return tierMax < 1 ? 1 : tierMax;
            }
            var d = ColumnDistance(index, count) - 0.5f;
            var drop = (int)Math.Floor((d < 0f ? 0f : d) / 1.5f);
            var tier = tierMax - drop;
            return tier < 2 ? 2 : tier;
        }

        private static float ColumnDistance(int index, int count)
        {
            return Math.Abs(index - (count - 1) / 2f);
        }

        public static float ScatterAngle(float baseAngle, float rand01, float arc)
        {
            return baseAngle + (rand01 - 0.5f) * arc;
        }

        public static float ScatterSpeed(float speed, float rand01, float jitter)
        {
            return speed * (1f - jitter * 0.5f + rand01 * jitter);
        }

        public static float Length(float dx, float dy)
        {
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        public static float LengthOrOne(float dx, float dy)
        {
            var d = (float)Math.Sqrt(dx * dx + dy * dy);
            return d <= 0f ? 1f : d;
        }

        public static float AngleDelta(float a, float b)
        {
            var d = (a - b + Pi) % Tau;
            if (d < 0f)
            {
                d += Tau;
            }
            return Math.Abs(d - Pi);
        }

        public static float TurnToward(float current, float target, float maxStep)
        {
            var delta = WrapAngle(target - current);
            if (delta > maxStep)
            {
                delta = maxStep;
            }
            else if (delta < -maxStep)
            {
                delta = -maxStep;
            }
            return current + delta;
        }

        private const float CloseTurnCap = 3f;

        public static float CloseTurn(float step, float baseStep, float moveStep, float dx, float dy)
        {
            var need = 2f * moveStep / LengthOrOne(dx, dy);
            return Math.Min(Math.Max(step, need), Math.Max(step, baseStep * CloseTurnCap));
        }

        private const double DragFramesPerSecond = 60.0;

        public static float FrameDrag(float drag, float dt)
        {
            return (float)Math.Pow(drag, dt * DragFramesPerSecond);
        }

        private const float CurveEpsilon = 1e-4f;

        public static float TurnByError(float current, float target, float maxStep, float gain, float curve)
        {
            var err = WrapAngle(target - current);
            var mag = Math.Abs(err) / Pi;
            if (curve > 0f && Math.Abs(curve - 1f) > CurveEpsilon)
            {
                mag = (float)Math.Pow(mag, curve);
            }
            
            var step = maxStep * mag * gain;
            if (step > maxStep)
            {
                step = maxStep;
            }
            
            if (err > step)
            {
                err = step;
            }
            else if (err < -step)
            {
                err = -step;
            }
            
            return current + err;
        }

        public static float TurnByLosRate(float current, float los, float lastLos, float maxStep,
            float gain, float dt)
        {
            if (dt <= 0f)
            {
                return current;
            }
            var rate = WrapAngle(los - lastLos) / dt;
            var step = rate * gain * dt;
            if (step > maxStep)
            {
                step = maxStep;
            }
            else if (step < -maxStep)
            {
                step = -maxStep;
            }
            return current + step;
        }

        public static void LeadPoint(float sx, float sy, float tx, float ty, float tvx, float tvy,
            float speed, float leadTime, out float ax, out float ay)
        {
            ax = tx;
            ay = ty;
            if (leadTime <= 0f)
            {
                return;
            }
            var t = leadTime;
            if (speed > 0f)
            {
                t *= Length(tx - sx, ty - sy) / speed;
            }
            ax = tx + tvx * t;
            ay = ty + tvy * t;
        }

        public static float LerpFactor(float rate, float dt)
        {
            var k = rate * dt;
            return k > 1f ? 1f : k;
        }

        
        private static float WrapAngle(float angle)
        {
            while (angle > Pi)
            {
                angle -= Tau;
            }
            
            while (angle < -Pi)
            {
                angle += Tau;
            }
            
            return angle;
        }
        
        public static float PullStep(float distance, float radius, float pull, float dt)
        {
            return radius <= 0f ? 0f : Math.Min(distance, (1f - distance / radius) * pull * dt);
        }
        
        public static float GetDistance(float x1, float x2, float y1, float y2)
        {
            var dx = x1 - x2;
            var dy = y1 - y2;
            return dx * dx + dy * dy;
        }
    }
}
