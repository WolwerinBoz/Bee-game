namespace BeeGame.Core
{
    public enum ThermalActivity
    {
        Resting,
        Shivering,
        Flying
    }

    /// <summary>
    /// Flight muscle (thorax) temperature. Real bees must warm their flight muscles to ~30 °C
    /// before they can take off, and in cold air they cannot keep them warm enough to fly.
    /// Model: dT/dt = heating(activity) - coolingRate * (T - airTemp)
    /// </summary>
    public sealed class ThoraxThermal
    {
        public float TemperatureC { get; private set; }

        public ThoraxThermal(float startTemperatureC)
        {
            TemperatureC = startTemperatureC;
        }

        public bool CanTakeOff => TemperatureC >= BeeConstants.MinTakeoffThoraxC;
        public bool CanSustainFlight => TemperatureC >= BeeConstants.MinSustainThoraxC;
        public bool IsOverheating => TemperatureC > BeeConstants.MaxSafeThoraxC;
        public bool IsInChillComa => TemperatureC < BeeConstants.ChillComaThoraxC;

        public void Step(float dt, float airTempC, ThermalActivity activity)
        {
            if (dt <= 0) return;
            float heating;
            switch (activity)
            {
                case ThermalActivity.Flying: heating = BeeConstants.FlightHeatRate; break;
                case ThermalActivity.Shivering: heating = IsInChillComa ? 0f : BeeConstants.ShiverHeatRate; break;
                default: heating = 0f; break;
            }

            // Exact solution of the linear ODE over dt (stable for any dt).
            float k = BeeConstants.ThoraxCoolingRate;
            float equilibrium = airTempC + heating / k;
            float decay = (float)System.Math.Exp(-k * dt);
            TemperatureC = equilibrium + (TemperatureC - equilibrium) * decay;
        }

        /// <summary>Highest thorax temperature reachable at this air temperature while flying.</summary>
        public static float FlightEquilibriumC(float airTempC) =>
            airTempC + BeeConstants.FlightHeatRate / BeeConstants.ThoraxCoolingRate;

        /// <summary>Seconds of shivering needed to reach take-off temperature (infinity if impossible).</summary>
        public static float WarmUpSecondsToTakeoff(float startC, float airTempC)
        {
            float target = BeeConstants.MinTakeoffThoraxC;
            if (startC >= target) return 0f;
            if (startC < BeeConstants.ChillComaThoraxC) return float.PositiveInfinity;
            float k = BeeConstants.ThoraxCoolingRate;
            float eq = airTempC + BeeConstants.ShiverHeatRate / k;
            if (eq <= target) return float.PositiveInfinity;
            return (float)(-System.Math.Log((eq - target) / (eq - startC)) / k);
        }
    }
}
