namespace BeeGame.Core
{
    /// <summary>
    /// Real honeybee (Apis mellifera worker) values used by the simulation.
    /// All values are approximate averages from bee physiology literature and are meant
    /// to be tuned later through Remote Config. Units: SI unless the name says otherwise.
    /// </summary>
    public static class BeeConstants
    {
        // --- Body -------------------------------------------------------------
        /// <summary>Worker body mass (~90–110 mg).</summary>
        public const float BodyMassMg = 100f;

        /// <summary>Honey stomach (crop) capacity (~50–60 µl of nectar).</summary>
        public const float CropCapacityMg = 60f;

        /// <summary>Two pollen baskets together (~15–20 mg per load).</summary>
        public const float PollenCapacityMg = 20f;

        // --- Flight -----------------------------------------------------------
        /// <summary>Top air speed unloaded (~25–30 km/h).</summary>
        public const float MaxAirSpeed = 7.5f;

        /// <summary>Slow backwards / sideways drift speed.</summary>
        public const float MaxBackSpeed = 1.0f;

        /// <summary>Maximum climb rate unloaded.</summary>
        public const float MaxClimbRate = 2.0f;

        /// <summary>Gentle descent used when the bee wants to land.</summary>
        public const float LandingDescentRate = 0.6f;

        /// <summary>Maximum change of air velocity per second (agility).</summary>
        public const float MaxAcceleration = 12f;

        /// <summary>Turn rate unloaded (radians/s, ~250°/s).</summary>
        public const float TurnRate = 4.4f;

        /// <summary>Approximate falling speed of a bee that cannot fly (no lift).</summary>
        public const float TerminalFallSpeed = 4.5f;

        public const float Gravity = 9.81f;

        // --- Energy -----------------------------------------------------------
        /// <summary>Flight metabolic power per kg body mass (~400–500 W/kg).</summary>
        public const float FlightPowerPerKg = 450f;

        /// <summary>Energy content of sugar (~16 J per mg).</summary>
        public const float SugarJoulesPerMg = 16f;

        /// <summary>Flight muscle mechanical efficiency used for the extra cost of climbing.</summary>
        public const float MuscleEfficiency = 0.15f;

        /// <summary>Air speed with the lowest flight cost.</summary>
        public const float OptimalAirSpeed = 5.5f;

        /// <summary>Resting metabolism as a fraction of flight power.</summary>
        public const float RestingPowerFraction = 0.04f;

        /// <summary>Shivering (warm-up) metabolism as a fraction of flight power.</summary>
        public const float ShiverPowerFraction = 0.7f;

        /// <summary>Sugar circulating in the blood (hemolymph) that powers the muscles directly.</summary>
        public const float HemolymphSugarMaxMg = 1.0f;

        /// <summary>How fast sugar moves from the crop into the blood.</summary>
        public const float CropToHemolymphMgPerSec = 0.05f;

        // --- Thorax temperature ----------------------------------------------
        /// <summary>Flight muscles must be at least this warm to take off (°C).</summary>
        public const float MinTakeoffThoraxC = 30f;

        /// <summary>Below this the muscles can no longer keep the bee in the air (°C).</summary>
        public const float MinSustainThoraxC = 27f;

        /// <summary>Above this the bee overheats (°C).</summary>
        public const float MaxSafeThoraxC = 46f;

        /// <summary>Heat loss rate toward air temperature (per second).</summary>
        public const float ThoraxCoolingRate = 0.01f;

        /// <summary>Heating from flight muscles while flying (°C/s). Equilibrium excess = this / cooling rate (~22 °C).</summary>
        public const float FlightHeatRate = 0.22f;

        /// <summary>Heating while shivering to warm up (°C/s).</summary>
        public const float ShiverHeatRate = 0.3f;

        /// <summary>Below this thorax temperature the muscles are in chill coma and cannot shiver (°C).</summary>
        public const float ChillComaThoraxC = 10f;

        /// <summary>Temperature inside a healthy hive brood nest (°C).</summary>
        public const float HiveBroodTempC = 35f;

        // --- Helpers -----------------------------------------------------------
        public static float BodyMassKg => BodyMassMg * 1e-6f;
    }
}
