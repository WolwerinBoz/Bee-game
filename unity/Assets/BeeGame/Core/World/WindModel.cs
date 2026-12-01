using System;

namespace BeeGame.Core
{
    /// <summary>
    /// Deterministic wind field. A prevailing wind slowly changes direction and strength over time,
    /// and gusts vary in space and time. Shelter (behind trees, among plants, inside the hive)
    /// is applied as a 0–1 factor by the engine layer.
    /// </summary>
    public sealed class WindModel
    {
        /// <summary>Average wind speed in open air (m/s). A light breeze is ~2–3 m/s.</summary>
        public float BaseSpeed { get; set; } = 2.5f;
        /// <summary>How strong gusts are relative to the base speed (0–1).</summary>
        public float Gustiness { get; set; } = 0.5f;
        /// <summary>Hard limit for safety.</summary>
        public float MaxSpeed { get; set; } = 15f;

        private readonly Noise _directionNoise;
        private readonly Noise _strengthNoise;
        private readonly Noise _gustNoise;

        public WindModel(int seed)
        {
            _directionNoise = new Noise(seed);
            _strengthNoise = new Noise(seed + 101);
            _gustNoise = new Noise(seed + 202);
        }

        /// <summary>Direction the prevailing wind blows TOWARD, in radians (0 = north).</summary>
        public float PrevailingHeading(double timeSeconds) =>
            (float)(_directionNoise.Sample1D(timeSeconds / 600.0) * 4.0 * Math.PI);

        /// <summary>Wind velocity at a position (metres) and time (seconds).</summary>
        /// <param name="shelter01">0 = open air, 1 = fully sheltered (no wind).</param>
        public Vec3 Sample(Vec3 position, double timeSeconds, float shelter01 = 0f)
        {
            float exposure = 1f - BeeMath.Clamp01(shelter01);
            if (exposure <= 0f) return Vec3.Zero;

            float strength = BaseSpeed * (0.6f + 0.8f * _strengthNoise.Sample1D(timeSeconds / 300.0));
            float gust = (_gustNoise.Sample3D(position.X / 15.0, position.Z / 15.0, timeSeconds / 4.0) - 0.5f) * 2f;
            strength *= 1f + Gustiness * gust;
            strength = BeeMath.Clamp(strength, 0f, MaxSpeed);

            float heading = PrevailingHeading(timeSeconds)
                            + (_gustNoise.Sample3D(position.X / 25.0 + 50, position.Z / 25.0, timeSeconds / 8.0) - 0.5f) * 0.6f;

            Vec3 horizontal = Vec3.FromHeading(heading) * strength;
            float vertical = (_gustNoise.Sample3D(position.X / 10.0, position.Y / 10.0 + 100, timeSeconds / 3.0) - 0.5f) * 0.3f * strength;

            return new Vec3(horizontal.X, vertical, horizontal.Z) * exposure;
        }
    }
}
