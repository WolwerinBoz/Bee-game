using System;

namespace BeeGame.Core
{
    /// <summary>Metabolic power of a bee in different activities.</summary>
    public static class FlightEnergetics
    {
        /// <summary>
        /// Flight power in watts.
        /// Base: ~450 W/kg body mass. Carrying a load raises the cost; flying much slower or faster
        /// than the optimal speed costs a little more (hovering ~10% more); climbing adds the
        /// mechanical work of lifting the total mass divided by muscle efficiency.
        /// </summary>
        public static float FlightPowerW(float loadMg, float airSpeed, float climbRate)
        {
            float bodyKg = BeeConstants.BodyMassKg;
            float loadRatio = MathF.Max(0f, loadMg) / BeeConstants.BodyMassMg;

            float basePower = bodyKg * BeeConstants.FlightPowerPerKg;
            float loadFactor = 1f + 0.6f * loadRatio;
            float speedDev = airSpeed / BeeConstants.OptimalAirSpeed - 1f;
            float speedFactor = 1f + 0.1f * speedDev * speedDev;

            float power = basePower * loadFactor * speedFactor;

            if (climbRate > 0f)
            {
                float totalKg = (BeeConstants.BodyMassMg + MathF.Max(0f, loadMg)) * 1e-6f;
                power += totalKg * BeeConstants.Gravity * climbRate / BeeConstants.MuscleEfficiency;
            }
            return power;
        }

        public static float RestingPowerW =>
            BeeConstants.BodyMassKg * BeeConstants.FlightPowerPerKg * BeeConstants.RestingPowerFraction;

        public static float ShiverPowerW =>
            BeeConstants.BodyMassKg * BeeConstants.FlightPowerPerKg * BeeConstants.ShiverPowerFraction;

        /// <summary>Converts power (W) to sugar burned per second (mg/s).</summary>
        public static float SugarMgPerSecond(float powerW) => powerW / BeeConstants.SugarJoulesPerMg;
    }
}
