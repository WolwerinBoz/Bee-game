using System;

namespace BeeGame.Core
{
    /// <summary>
    /// Air temperature through the year and the day (temperate climate, ~50° N).
    /// Phase 1 version: smooth seasonal curve + daily curve (coldest before dawn, warmest mid-afternoon)
    /// + a little deterministic day-to-day variation. Weather systems come in Phase 2.
    /// </summary>
    public sealed class ClimateModel
    {
        /// <summary>Yearly mean air temperature (°C).</summary>
        public float AnnualMeanC { get; set; } = 10f;
        /// <summary>Half the difference between summer and winter means (°C).</summary>
        public float SeasonalAmplitudeC { get; set; } = 9f;
        /// <summary>Half the difference between afternoon high and dawn low (°C).</summary>
        public float DailyAmplitudeC { get; set; } = 5f;
        /// <summary>Random day-to-day swing (°C).</summary>
        public float DayToDayVariationC { get; set; } = 3f;

        private readonly Noise _noise;

        public ClimateModel(int seed)
        {
            _noise = new Noise(seed);
        }

        /// <summary>Mean temperature of a calendar day (warmest around late July).</summary>
        public float DailyMeanC(double calendarDay)
        {
            // Peak ~day 200 (mid/late July), minimum ~day 17 (mid January).
            double phase = 2 * Math.PI * (calendarDay - 200.0) / 365.0;
            return AnnualMeanC + SeasonalAmplitudeC * (float)Math.Cos(phase);
        }

        public float AirTemperatureC(GameClock clock)
        {
            float mean = DailyMeanC(clock.CalendarDayOfYear);

            // Coldest at ~05:00, warmest at ~15:00.
            double h = clock.TimeOfDayHours;
            float daily = DailyAmplitudeC * (float)Math.Cos(2 * Math.PI * (h - 15.0) / 24.0);

            float variation = (_noise.Sample1D(clock.TotalGameDays * 0.5) - 0.5f) * 2f * DayToDayVariationC;
            return mean + daily + variation;
        }
    }
}
