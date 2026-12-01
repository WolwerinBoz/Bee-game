using System;
using BeeGame.Core;
using Xunit;

namespace BeeGame.Core.Tests
{
    public class HoneyStomachTests
    {
        [Fact]
        public void MixesConcentrationsByMass()
        {
            var crop = new HoneyStomach(60f);
            crop.AddNectar(20f, 0.2f);
            crop.AddNectar(20f, 0.6f);
            Assert.Equal(40f, crop.NectarMg, 3);
            Assert.Equal(0.4f, crop.SugarFraction, 3);
            Assert.Equal(16f, crop.SugarMg, 3);
        }

        [Fact]
        public void NeverOverfills()
        {
            var crop = new HoneyStomach(60f);
            float taken = crop.AddNectar(100f, 0.3f);
            Assert.Equal(60f, taken, 3);
            Assert.Equal(1f, crop.Fill01, 3);
            Assert.Equal(0f, crop.AddNectar(5f, 0.3f), 3);
        }

        [Fact]
        public void TakingSugarRemovesNectarWithItsWater()
        {
            var crop = new HoneyStomach(60f);
            crop.AddNectar(40f, 0.5f);
            float got = crop.TakeSugar(5f);
            Assert.Equal(5f, got, 3);
            Assert.Equal(30f, crop.NectarMg, 3);   // 5 mg sugar came out of 10 mg nectar
            Assert.Equal(0.5f, crop.SugarFraction, 3);
        }

        [Fact]
        public void UnloadEmptiesCrop()
        {
            var crop = new HoneyStomach();
            crop.AddNectar(30f, 0.4f);
            var (mass, sugar) = crop.Unload();
            Assert.Equal(30f, mass, 3);
            Assert.Equal(0.4f, sugar, 3);
            Assert.Equal(0f, crop.NectarMg);
        }
    }

    public class EnergeticsTests
    {
        [Fact]
        public void UnloadedCruiseBurnsAboutTenMgSugarPerHour()
        {
            // Literature: ~0.4–0.5 W/g in flight → roughly 8–12 mg sugar per hour for a 100 mg bee.
            float power = FlightEnergetics.FlightPowerW(0f, BeeConstants.OptimalAirSpeed, 0f);
            float mgPerHour = FlightEnergetics.SugarMgPerSecond(power) * 3600f;
            Assert.InRange(mgPerHour, 8f, 12f);
        }

        [Fact]
        public void LoadAndClimbCostMore()
        {
            float empty = FlightEnergetics.FlightPowerW(0f, 5.5f, 0f);
            float loaded = FlightEnergetics.FlightPowerW(60f, 5.5f, 0f);
            float climbing = FlightEnergetics.FlightPowerW(0f, 5.5f, 1.5f);
            Assert.True(loaded > empty * 1.2f);
            Assert.True(climbing > empty * 1.2f);
        }

        [Fact]
        public void HoveringCostsSlightlyMoreThanCruising()
        {
            float cruise = FlightEnergetics.FlightPowerW(0f, BeeConstants.OptimalAirSpeed, 0f);
            float hover = FlightEnergetics.FlightPowerW(0f, 0f, 0f);
            Assert.InRange(hover / cruise, 1.05f, 1.2f);
        }

        [Fact]
        public void RestingIsMuchCheaperThanShiveringWhichIsCheaperThanFlying()
        {
            float fly = FlightEnergetics.FlightPowerW(0f, 5.5f, 0f);
            Assert.True(FlightEnergetics.RestingPowerW < FlightEnergetics.ShiverPowerW);
            Assert.True(FlightEnergetics.ShiverPowerW < fly);
        }
    }

    public class ThoraxTests
    {
        [Fact]
        public void WarmUpFromMildMorningTakesUnderAMinute()
        {
            float seconds = ThoraxThermal.WarmUpSecondsToTakeoff(18f, 18f);
            Assert.InRange(seconds, 20f, 60f);
        }

        [Fact]
        public void ChillComaPreventsWarmUp()
        {
            Assert.True(float.IsPositiveInfinity(ThoraxThermal.WarmUpSecondsToTakeoff(8f, 8f)));
            var t = new ThoraxThermal(8f);
            t.Step(60f, 8f, ThermalActivity.Shivering);
            Assert.InRange(t.TemperatureC, 7.9f, 8.1f);
        }

        [Fact]
        public void FlightCannotBeSustainedBelowAboutFiveDegrees()
        {
            // Real bees rarely fly below ~10 °C; the model gives up a few degrees lower.
            Assert.True(ThoraxThermal.FlightEquilibriumC(4f) < BeeConstants.MinSustainThoraxC);
            Assert.True(ThoraxThermal.FlightEquilibriumC(12f) > BeeConstants.MinTakeoffThoraxC);
        }

        [Fact]
        public void StepMatchesAnalyticWarmUpTime()
        {
            var t = new ThoraxThermal(18f);
            float expected = ThoraxThermal.WarmUpSecondsToTakeoff(18f, 18f);
            float elapsed = 0f;
            while (!t.CanTakeOff && elapsed < 600f)
            {
                t.Step(0.02f, 18f, ThermalActivity.Shivering);
                elapsed += 0.02f;
            }
            Assert.InRange(elapsed, expected - 0.1f, expected + 0.1f);
        }
    }

    public class FlightModelTests
    {
        [Fact]
        public void ReachesTopSpeedInStillAir()
        {
            var f = new FlightModel(Vec3.Zero);
            f.TakeOff();
            var input = new FlightInput { Throttle = 1f, WantsToFly = true };
            for (int i = 0; i < 200; i++) f.Step(0.02f, input, Vec3.Zero, 0f);
            Assert.InRange(f.GroundSpeed, BeeConstants.MaxAirSpeed - 0.05f, BeeConstants.MaxAirSpeed + 0.35f);
        }

        [Fact]
        public void LoadedBeeIsSlower()
        {
            Assert.True(FlightModel.MaxSpeedFor(60f) < FlightModel.MaxSpeedFor(0f) * 0.8f);
            Assert.True(FlightModel.MaxClimbFor(60f) < FlightModel.MaxClimbFor(0f));
            Assert.True(FlightModel.TurnRateFor(60f) < FlightModel.TurnRateFor(0f));
        }

        [Fact]
        public void HoveringBeeDriftsWithTheWind()
        {
            var f = new FlightModel(Vec3.Zero);
            f.TakeOff();
            var wind = new Vec3(2f, 0f, 0f);
            for (int i = 0; i < 300; i++) f.Step(0.02f, FlightInput.Hover, wind, 0f);
            // Hovering = zero air speed, so ground velocity equals the wind.
            Assert.InRange(f.Velocity.X, 1.9f, 2.1f);
            Assert.True(f.Position.X > 5f);
        }

        [Fact]
        public void HeadwindReducesGroundSpeed()
        {
            var f = new FlightModel(Vec3.Zero, heading: 0f); // facing north
            f.TakeOff();
            var input = new FlightInput { Throttle = 1f, WantsToFly = true };
            var headwind = new Vec3(0f, 0f, -3f);
            for (int i = 0; i < 300; i++) f.Step(0.02f, input, headwind, 0f);
            Assert.InRange(f.Velocity.Z, BeeConstants.MaxAirSpeed - 3.2f, BeeConstants.MaxAirSpeed - 2.8f);
        }

        [Fact]
        public void LandingIntentDescendsGently()
        {
            var f = new FlightModel(new Vec3(0f, 5f, 0f));
            f.TakeOff();
            var input = new FlightInput { WantsToFly = false };
            for (int i = 0; i < 200; i++) f.Step(0.02f, input, Vec3.Zero, 0f);
            Assert.InRange(f.Velocity.Y, -BeeConstants.LandingDescentRate - 0.05f, -BeeConstants.LandingDescentRate + 0.05f);
        }

        [Fact]
        public void FallingApproachesTerminalSpeed()
        {
            var f = new FlightModel(new Vec3(0f, 50f, 0f));
            f.TakeOff();
            f.LoseLift();
            for (int i = 0; i < 300; i++) f.Step(0.02f, FlightInput.Hover, Vec3.Zero, 0f);
            Assert.InRange(-f.Velocity.Y, BeeConstants.TerminalFallSpeed - 0.1f, BeeConstants.TerminalFallSpeed + 0.1f);
        }

        [Fact]
        public void ContactRemovesInwardVelocity()
        {
            var f = new FlightModel(Vec3.Zero) { Velocity = new Vec3(1f, -2f, 0f) };
            f.ResolveContact(Vec3.Up);
            Assert.Equal(0f, f.Velocity.Y, 4);
            Assert.Equal(1f, f.Velocity.X, 4);
        }
    }

    public class BeeSimulationTests
    {
        private static void Run(BeeSimulation bee, FlightInput input, float seconds, float airTemp, Vec3 wind = default)
        {
            const float dt = 0.02f;
            int steps = (int)(seconds / dt);
            for (int i = 0; i < steps; i++) bee.Step(dt, input, wind, airTemp);
        }

        [Fact]
        public void WarmBeeTakesOffImmediately()
        {
            var bee = new BeeSimulation(Vec3.Zero, 0f, BeeConstants.HiveBroodTempC, 3f);
            Run(bee, FlightInput.Hover, 0.1f, 20f);
            Assert.Equal(FlightMode.Flying, bee.Flight.Mode);
        }

        [Fact]
        public void ColdBeeWarmsUpFirstThenTakesOff()
        {
            var bee = new BeeSimulation(Vec3.Zero, 0f, 15f, 3f);
            Run(bee, FlightInput.Hover, 1f, 15f);
            Assert.Equal(FlightMode.WarmingUp, bee.Flight.Mode);
            Run(bee, FlightInput.Hover, 120f, 15f);
            Assert.Equal(FlightMode.Flying, bee.Flight.Mode);
        }

        [Fact]
        public void BeeInVeryColdAirCannotTakeOff()
        {
            var bee = new BeeSimulation(Vec3.Zero, 0f, 3f, 3f);
            Run(bee, FlightInput.Hover, 300f, 3f);
            Assert.NotEqual(FlightMode.Flying, bee.Flight.Mode);
        }

        [Fact]
        public void OneKilometreCostsAboutHalfAMilligramOfSugar()
        {
            var bee = new BeeSimulation(Vec3.Zero, 0f, BeeConstants.HiveBroodTempC, 3f);
            var input = new FlightInput { Throttle = 1f, WantsToFly = true };
            while (bee.Flight.Position.Length < 1000f) bee.Step(0.02f, input, Vec3.Zero, 22f);
            // ~140 s of flight at ~2.8 µg/s ≈ 0.4 mg.
            Assert.InRange(bee.SugarBurnedMg, 0.3f, 0.6f);
            Assert.Equal(FlightMode.Flying, bee.Flight.Mode);
        }

        [Fact]
        public void RunningOutOfSugarMakesTheBeeFall()
        {
            var bee = new BeeSimulation(new Vec3(0f, 100f, 0f), 0f, BeeConstants.HiveBroodTempC, 0f);
            var input = new FlightInput { Throttle = 1f, WantsToFly = true };
            // Only the 1 mg of blood sugar: ~6 minutes of flight.
            Run(bee, input, 600f, 22f);
            Assert.True(bee.IsExhausted);
            Assert.Equal(FlightMode.Falling, bee.Flight.Mode);
        }

        [Fact]
        public void FuelComesFromTheCrop()
        {
            var bee = new BeeSimulation(Vec3.Zero, 0f, BeeConstants.HiveBroodTempC, 3f);
            float cropSugarBefore = bee.Crop.SugarMg;
            Run(bee, new FlightInput { Throttle = 1f, WantsToFly = true }, 300f, 22f);
            Assert.True(bee.Crop.SugarMg < cropSugarBefore);
            Assert.InRange(bee.HemolymphSugarMg, 0.5f, BeeConstants.HemolymphSugarMaxMg);
        }

        [Fact]
        public void PollenBasketsHaveALimit()
        {
            var bee = new BeeSimulation(Vec3.Zero, 0f, 35f, 0f);
            Assert.Equal(15f, bee.AddPollen(15f), 3);
            Assert.Equal(5f, bee.AddPollen(15f), 3);
            Assert.Equal(20f, bee.UnloadPollen(), 3);
        }
    }

    public class ClockTests
    {
        [Fact]
        public void TwoRealHoursIsOneGameDay()
        {
            var c = GameClock.FromRealSeconds(7200);
            Assert.Equal(1, c.DayIndex);
            Assert.Equal(0.0, c.TimeOfDayHours, 6);
        }

        [Fact]
        public void OneRealWeekIsOneSeasonAndOneMonthIsAYear()
        {
            double week = 7 * 24 * 3600;
            Assert.Equal(Season.Summer, GameClock.FromRealSeconds(week + 1).Season);
            Assert.Equal(Season.Autumn, GameClock.FromRealSeconds(2 * week + 1).Season);
            Assert.Equal(Season.Winter, GameClock.FromRealSeconds(3 * week + 1).Season);
            var nextYear = GameClock.FromRealSeconds(4 * week + 1);
            Assert.Equal(Season.Spring, nextYear.Season);
            Assert.Equal(1, nextYear.Year);
        }

        [Fact]
        public void GameYearMapsOntoTheCalendar()
        {
            Assert.InRange(new GameClock(0).CalendarDayOfYear, 78.9, 79.1);                       // spring equinox
            Assert.InRange(new GameClock(84).CalendarDayOfYear, 169, 173);                         // summer solstice
            Assert.InRange(new GameClock(168).CalendarDayOfYear, 260, 264);                        // autumn equinox
            Assert.InRange(new GameClock(252).CalendarDayOfYear, 352, 356);                        // winter solstice
        }
    }

    public class SunTests
    {
        [Fact]
        public void NoonOnSummerSolsticeAt50North()
        {
            var sun = SunCalculator.Compute(50.0, 172, 12.0);
            Assert.InRange(sun.ElevationDeg, 62.5f, 64f);       // 90 - 50 + 23.44
            Assert.InRange(sun.AzimuthDeg, 179f, 181f);         // due south
        }

        [Fact]
        public void EquinoxSunRisesEastAndSetsWest()
        {
            var morning = SunCalculator.Compute(50.0, 80, 6.0);
            var evening = SunCalculator.Compute(50.0, 80, 18.0);
            Assert.InRange(morning.ElevationDeg, -1.5f, 1.5f);
            Assert.InRange(morning.AzimuthDeg, 85f, 95f);
            Assert.InRange(evening.AzimuthDeg, 265f, 275f);
        }

        [Fact]
        public void SunMovesClockwiseDuringTheDay()
        {
            // This is what makes waggle dances point differently at 9:00 and 15:00.
            var a = SunCalculator.Compute(50.0, 172, 9.0);
            var b = SunCalculator.Compute(50.0, 172, 15.0);
            Assert.True(a.AzimuthDeg < 180f && b.AzimuthDeg > 180f);
        }

        [Fact]
        public void DayLengthChangesWithSeason()
        {
            Assert.InRange(SunCalculator.DayLengthHours(50, 172), 15.8, 16.6);
            Assert.InRange(SunCalculator.DayLengthHours(50, 355), 7.8, 8.4);
            Assert.InRange(SunCalculator.DayLengthHours(50, 80), 11.8, 12.2);
        }

        [Fact]
        public void DirectionVectorPointsUpAtNoon()
        {
            var sun = SunCalculator.Compute(50.0, 172, 12.0);
            Vec3 d = sun.Direction;
            Assert.True(d.Y > 0.85f && d.Z < 0f);   // high, toward the south
            Assert.InRange(d.Length, 0.999f, 1.001f);
        }
    }

    public class ClimateTests
    {
        [Fact]
        public void SummerAfternoonIsWarmerThanWinterDawn()
        {
            var climate = new ClimateModel(1);
            float summerAfternoon = climate.AirTemperatureC(new GameClock(84 + 15.0 / 24));   // summer start, 15:00
            float winterDawn = climate.AirTemperatureC(new GameClock(252 + 5.0 / 24));       // winter start, 05:00
            Assert.True(summerAfternoon > winterDawn + 10f);
        }

        [Fact]
        public void TemperatureIsDeterministic()
        {
            var a = new ClimateModel(7);
            var b = new ClimateModel(7);
            var t = new GameClock(123.456);
            Assert.Equal(a.AirTemperatureC(t), b.AirTemperatureC(t));
        }
    }

    public class WindTests
    {
        [Fact]
        public void DeterministicForSameSeed()
        {
            var a = new WindModel(42);
            var b = new WindModel(42);
            var p = new Vec3(12f, 3f, -40f);
            Assert.Equal(a.Sample(p, 1234.5), b.Sample(p, 1234.5));
        }

        [Fact]
        public void StaysWithinReasonableLimits()
        {
            var w = new WindModel(3) { BaseSpeed = 3f };
            var rng = new Random(1);
            for (int i = 0; i < 2000; i++)
            {
                var p = new Vec3((float)rng.NextDouble() * 500f, (float)rng.NextDouble() * 20f, (float)rng.NextDouble() * 500f);
                float speed = w.Sample(p, rng.NextDouble() * 100000).Length;
                Assert.InRange(speed, 0f, 8f);
            }
        }

        [Fact]
        public void ShelterBlocksWind()
        {
            var w = new WindModel(5);
            Assert.Equal(Vec3.Zero, w.Sample(new Vec3(1, 1, 1), 50, 1f));
            float open = w.Sample(new Vec3(1, 1, 1), 50, 0f).Length;
            float half = w.Sample(new Vec3(1, 1, 1), 50, 0.5f).Length;
            Assert.InRange(half, open * 0.49f, open * 0.51f);
        }

        [Fact]
        public void ChangesSmoothlyOverTime()
        {
            var w = new WindModel(9);
            var p = new Vec3(10, 2, 10);
            Vec3 prev = w.Sample(p, 0);
            for (double t = 0.05; t < 60; t += 0.05)
            {
                Vec3 now = w.Sample(p, t);
                Assert.True((now - prev).Length < 0.5f, $"wind jumped at t={t}");
                prev = now;
            }
        }
    }
}
