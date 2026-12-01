using BeeGame.Core;
using UnityEngine;

namespace BeeGame
{
    /// <summary>
    /// Conversion between the simulation (metres) and Unity world units.
    /// A bee is ~1.5 cm long, so 1 Unity unit = 10 cm keeps the bee at 0.15 units:
    /// big enough for stable physics queries, small enough for a large world.
    /// Axes are the same in both: X = east, Y = up, Z = north.
    /// </summary>
    public static class WorldScale
    {
        public const float UnitsPerMeter = 10f;
        public const float MetersPerUnit = 1f / UnitsPerMeter;

        public static Vec3 ToSim(Vector3 world) =>
            new Vec3(world.x * MetersPerUnit, world.y * MetersPerUnit, world.z * MetersPerUnit);

        public static Vector3 ToWorld(Vec3 sim) =>
            new Vector3(sim.X * UnitsPerMeter, sim.Y * UnitsPerMeter, sim.Z * UnitsPerMeter);

        /// <summary>Converts a velocity/direction without scaling (m/s stays m/s).</summary>
        public static Vector3 ToVector3(Vec3 v) => new Vector3(v.X, v.Y, v.Z);

        public static Vec3 ToVec3(Vector3 v) => new Vec3(v.x, v.y, v.z);

        public static float Meters(float meters) => meters * UnitsPerMeter;
    }
}
