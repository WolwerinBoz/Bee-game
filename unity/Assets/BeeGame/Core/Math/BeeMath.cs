using System;

namespace BeeGame.Core
{
    public static class BeeMath
    {
        public const float Deg2Rad = MathF.PI / 180f;
        public const float Rad2Deg = 180f / MathF.PI;

        public static float Clamp(float v, float min, float max) => v < min ? min : (v > max ? max : v);
        public static float Clamp01(float v) => Clamp(v, 0f, 1f);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);

        public static float SmoothStep(float t)
        {
            t = Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        /// <summary>Wraps an angle in radians to [-PI, PI).</summary>
        public static float WrapAngle(float rad)
        {
            float twoPi = 2f * MathF.PI;
            rad %= twoPi;
            if (rad >= MathF.PI) rad -= twoPi;
            if (rad < -MathF.PI) rad += twoPi;
            return rad;
        }

        /// <summary>Positive modulo for doubles.</summary>
        public static double Mod(double a, double m)
        {
            double r = a % m;
            return r < 0 ? r + m : r;
        }
    }
}
