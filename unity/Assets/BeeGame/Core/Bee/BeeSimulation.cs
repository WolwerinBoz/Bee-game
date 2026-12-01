using System;

namespace BeeGame.Core
{
    /// <summary>
    /// One bee: flight + energy + thorax temperature + what she carries.
    /// This is the single place that decides what the bee can do each step,
    /// so the phone and the server use exactly the same rules.
    /// </summary>
    public sealed class BeeSimulation
    {
        public FlightModel Flight { get; }
        public ThoraxThermal Thorax { get; }
        public HoneyStomach Crop { get; }

        /// <summary>Sugar in the blood that powers the muscles right now (mg).</summary>
        public float HemolymphSugarMg { get; private set; }

        /// <summary>Pollen packed in the leg baskets (mg).</summary>
        public float PollenMg { get; private set; }

        /// <summary>Power used in the last step (W).</summary>
        public float CurrentPowerW { get; private set; }

        /// <summary>Total sugar burned since creation (mg).</summary>
        public float SugarBurnedMg { get; private set; }

        public BeeSimulation(Vec3 position, float heading, float startThoraxC, float startFuelSugarMg)
        {
            Flight = new FlightModel(position, heading);
            Thorax = new ThoraxThermal(startThoraxC);
            Crop = new HoneyStomach();
            HemolymphSugarMg = BeeConstants.HemolymphSugarMaxMg;
            if (startFuelSugarMg > 0f)
            {
                // Foragers leave the hive with a little honey as fuel (~50% sugar after mixing).
                Crop.AddNectar(startFuelSugarMg / 0.5f, 0.5f);
            }
        }

        public float LoadMg => Crop.NectarMg + PollenMg;
        public float TotalSugarMg => HemolymphSugarMg + Crop.SugarMg;
        public bool IsExhausted => TotalSugarMg <= 1e-4f;

        /// <summary>Energy 0–1 relative to a full crop of 50% nectar (the HUD bar).</summary>
        public float Energy01 => BeeMath.Clamp01(TotalSugarMg / (BeeConstants.HemolymphSugarMaxMg + BeeConstants.CropCapacityMg * 0.5f));

        /// <summary>Estimated seconds of flight left at the current flight cost.</summary>
        public float FlightSecondsLeft
        {
            get
            {
                float burn = FlightEnergetics.SugarMgPerSecond(FlightEnergetics.FlightPowerW(LoadMg, BeeConstants.OptimalAirSpeed, 0f));
                return burn > 0 ? TotalSugarMg / burn : float.PositiveInfinity;
            }
        }

        public float AddPollen(float mg)
        {
            float accepted = MathF.Max(0f, MathF.Min(mg, BeeConstants.PollenCapacityMg - PollenMg));
            PollenMg += accepted;
            return accepted;
        }

        public float UnloadPollen()
        {
            float p = PollenMg;
            PollenMg = 0f;
            return p;
        }

        /// <summary>Advances the bee by dt seconds.</summary>
        /// <param name="wind">Wind at the bee's position (m/s).</param>
        /// <param name="airTempC">Air temperature at the bee's position.</param>
        public void Step(float dt, FlightInput input, Vec3 wind, float airTempC)
        {
            if (dt <= 0f) return;
            FlightModel f = Flight;

            // 1. Decide mode changes (take-off, warm-up, losing or regaining lift).
            switch (f.Mode)
            {
                case FlightMode.Landed:
                    if (input.WantsToFly && !IsExhausted)
                    {
                        if (Thorax.CanTakeOff) f.TakeOff();
                        else f.SetWarmingUp();
                    }
                    break;

                case FlightMode.WarmingUp:
                    if (!input.WantsToFly || IsExhausted) f.CancelWarmUp();
                    else if (Thorax.CanTakeOff) f.TakeOff();
                    break;

                case FlightMode.Flying:
                    if (IsExhausted || !Thorax.CanSustainFlight) f.LoseLift();
                    break;

                case FlightMode.Falling:
                    if (!IsExhausted && Thorax.CanTakeOff) f.RegainLift();
                    break;
            }

            // 2. Move.
            f.Step(dt, input, wind, LoadMg);

            // 3. Energy and heat for this step's activity.
            ThermalActivity activity;
            switch (f.Mode)
            {
                case FlightMode.Flying:
                    CurrentPowerW = FlightEnergetics.FlightPowerW(LoadMg, f.AirSpeed, f.AirVelocity.Y);
                    activity = ThermalActivity.Flying;
                    break;
                case FlightMode.WarmingUp when !Thorax.IsInChillComa:
                    CurrentPowerW = FlightEnergetics.ShiverPowerW;
                    activity = ThermalActivity.Shivering;
                    break;
                default:
                    CurrentPowerW = FlightEnergetics.RestingPowerW;
                    activity = ThermalActivity.Resting;
                    break;
            }

            BurnSugar(FlightEnergetics.SugarMgPerSecond(CurrentPowerW) * dt);
            RefillHemolymph(dt);
            Thorax.Step(dt, airTempC, IsExhausted ? ThermalActivity.Resting : activity);
        }

        private void BurnSugar(float mg)
        {
            float fromBlood = MathF.Min(mg, HemolymphSugarMg);
            HemolymphSugarMg -= fromBlood;
            float rest = mg - fromBlood;
            if (rest > 0f) rest -= Crop.TakeSugar(rest);
            SugarBurnedMg += mg - MathF.Max(0f, rest);
        }

        private void RefillHemolymph(float dt)
        {
            float missing = BeeConstants.HemolymphSugarMaxMg - HemolymphSugarMg;
            if (missing <= 0f) return;
            float want = MathF.Min(missing, BeeConstants.CropToHemolymphMgPerSec * dt);
            HemolymphSugarMg += Crop.TakeSugar(want);
        }
    }
}
