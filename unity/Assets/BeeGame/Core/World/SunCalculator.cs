using System;

namespace BeeGame.Core
{
    public readonly struct SunPosition
    {
        /// <summary>Angle above the horizon in degrees (negative = below).</summary>
        public float ElevationDeg { get; }
        /// <summary>Compass direction in degrees: 0 = north, 90 = east, 180 = south, 270 = west.</summary>
        public float AzimuthDeg { get; }

        public SunPosition(float elevationDeg, float azimuthDeg)
        {
            ElevationDeg = elevationDeg;
            AzimuthDeg = azimuthDeg;
        }

        public bool IsUp => ElevationDeg > 0f;

        /// <summary>Unit vector from the ground toward the sun (X = east, Y = up, Z = north).</summary>
        public Vec3 Direction
        {
            get
            {
                float el = ElevationDeg * BeeMath.Deg2Rad;
                float az = AzimuthDeg * BeeMath.Deg2Rad;
                float h = MathF.Cos(el);
                return new Vec3(h * MathF.Sin(az), MathF.Sin(el), h * MathF.Cos(az));
            }
        }
    }

    /// <summary>
    /// Real solar position (simple astronomical formula, accurate to ~1°, enough for the
    /// bee's sun compass and waggle dance angles). Uses local solar time.
    /// </summary>
    public static class SunCalculator
    {
        /// <summary>Sun declination in degrees for a calendar day (1–365).</summary>
        public static double DeclinationDeg(double calendarDay) =>
            23.44 * Math.Sin(2 * Math.PI * (284.0 + calendarDay) / 365.0);

        public static SunPosition Compute(double latitudeDeg, double calendarDay, double solarHour)
        {
            double lat = latitudeDeg * Math.PI / 180.0;
            double dec = DeclinationDeg(calendarDay) * Math.PI / 180.0;
            double hourAngle = (solarHour - 12.0) * 15.0 * Math.PI / 180.0;

            double sinEl = Math.Sin(lat) * Math.Sin(dec) + Math.Cos(lat) * Math.Cos(dec) * Math.Cos(hourAngle);
            sinEl = Math.Max(-1.0, Math.Min(1.0, sinEl));
            double el = Math.Asin(sinEl);

            // Azimuth from north, clockwise.
            double az = Math.Atan2(
                Math.Sin(hourAngle),
                Math.Cos(hourAngle) * Math.Sin(lat) - Math.Tan(dec) * Math.Cos(lat));
            double azDeg = BeeMath.Mod(az * 180.0 / Math.PI + 180.0, 360.0);

            return new SunPosition((float)(el * 180.0 / Math.PI), (float)azDeg);
        }

        public static SunPosition Compute(double latitudeDeg, GameClock clock) =>
            Compute(latitudeDeg, clock.CalendarDayOfYear, clock.TimeOfDayHours);

        /// <summary>Hours of daylight (sun above the horizon) for a latitude and calendar day.</summary>
        public static double DayLengthHours(double latitudeDeg, double calendarDay)
        {
            double lat = latitudeDeg * Math.PI / 180.0;
            double dec = DeclinationDeg(calendarDay) * Math.PI / 180.0;
            double cosH = -Math.Tan(lat) * Math.Tan(dec);
            if (cosH <= -1) return 24.0;
            if (cosH >= 1) return 0.0;
            return 2.0 * Math.Acos(cosH) * 180.0 / Math.PI / 15.0;
        }
    }
}
