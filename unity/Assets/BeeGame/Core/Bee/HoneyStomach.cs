using System;

namespace BeeGame.Core
{
    /// <summary>
    /// The honey stomach (crop). Holds nectar the bee carries home; the bee also burns
    /// sugar from it as flight fuel, as real foragers do.
    /// </summary>
    public sealed class HoneyStomach
    {
        public float CapacityMg { get; }

        /// <summary>Total nectar mass in the crop (sugar + water).</summary>
        public float NectarMg { get; private set; }

        /// <summary>Sugar fraction of the nectar (0–1).</summary>
        public float SugarFraction { get; private set; }

        public float SugarMg => NectarMg * SugarFraction;
        public float FreeSpaceMg => CapacityMg - NectarMg;
        public float Fill01 => CapacityMg > 0 ? NectarMg / CapacityMg : 0f;

        public HoneyStomach(float capacityMg = BeeConstants.CropCapacityMg)
        {
            if (capacityMg <= 0) throw new ArgumentOutOfRangeException(nameof(capacityMg));
            CapacityMg = capacityMg;
        }

        /// <summary>Adds nectar (mixing concentrations). Returns the amount actually taken.</summary>
        public float AddNectar(float massMg, float sugarFraction)
        {
            if (massMg <= 0) return 0f;
            sugarFraction = BeeMath.Clamp01(sugarFraction);
            float accepted = MathF.Min(massMg, FreeSpaceMg);
            if (accepted <= 0) return 0f;

            float totalSugar = SugarMg + accepted * sugarFraction;
            NectarMg += accepted;
            SugarFraction = NectarMg > 0 ? totalSugar / NectarMg : 0f;
            return accepted;
        }

        /// <summary>Removes up to <paramref name="sugarMg"/> of sugar (with its water). Returns sugar removed.</summary>
        public float TakeSugar(float sugarMg)
        {
            if (sugarMg <= 0 || SugarFraction <= 0 || NectarMg <= 0) return 0f;
            float removedSugar = MathF.Min(sugarMg, SugarMg);
            NectarMg -= removedSugar / SugarFraction;
            if (NectarMg < 1e-6f)
            {
                NectarMg = 0f;
                SugarFraction = 0f;
            }
            return removedSugar;
        }

        /// <summary>Gives all nectar to a receiver bee (unloading at the hive).</summary>
        public (float nectarMg, float sugarFraction) Unload()
        {
            var result = (NectarMg, SugarFraction);
            NectarMg = 0f;
            SugarFraction = 0f;
            return result;
        }
    }
}
