using System;

namespace BeeGame.Core
{
    public enum Season
    {
        Spring = 0,
        Summer = 1,
        Autumn = 2,
        Winter = 3
    }

    /// <summary>
    /// Shared world clock (design section 5.1):
    /// 1 game day = 2 real hours, 1 season = 84 game days = 1 real week, 1 year = 4 seasons = 1 real month.
    /// The whole world shares one clock, so it is computed only from real elapsed time.
    /// </summary>
    public readonly struct GameClock
    {
        public const double RealSecondsPerGameDay = 2 * 60 * 60;   // 7200
        public const int GameDaysPerSeason = 84;
        public const int SeasonsPerYear = 4;
        public const int GameDaysPerYear = GameDaysPerSeason * SeasonsPerYear; // 336

        /// <summary>Calendar day of year (1–365) of the spring equinox, used for the sun.</summary>
        public const double SpringEquinoxCalendarDay = 79.0;

        /// <summary>Game days elapsed since the world epoch (fractional).</summary>
        public double TotalGameDays { get; }

        public GameClock(double totalGameDays)
        {
            TotalGameDays = totalGameDays;
        }

        public static GameClock FromRealSeconds(double realSecondsSinceEpoch) =>
            new GameClock(realSecondsSinceEpoch / RealSecondsPerGameDay);

        public static GameClock FromUtc(DateTime utcNow, DateTime worldEpochUtc) =>
            FromRealSeconds((utcNow - worldEpochUtc).TotalSeconds);

        public long DayIndex => (long)Math.Floor(TotalGameDays);

        /// <summary>Hour of the game day, 0–24.</summary>
        public double TimeOfDayHours => BeeMath.Mod(TotalGameDays, 1.0) * 24.0;

        /// <summary>Day within the game year, 0–335.</summary>
        public int DayOfYear => (int)BeeMath.Mod(Math.Floor(TotalGameDays), GameDaysPerYear);

        public Season Season => (Season)(DayOfYear / GameDaysPerSeason);

        /// <summary>Day within the season, 0–83.</summary>
        public int DayOfSeason => DayOfYear % GameDaysPerSeason;

        public long Year => (long)Math.Floor(TotalGameDays / GameDaysPerYear);

        /// <summary>Fraction through the year (0 = start of spring).</summary>
        public double YearFraction => BeeMath.Mod(TotalGameDays, GameDaysPerYear) / GameDaysPerYear;

        /// <summary>
        /// Equivalent real calendar day (1–365) for sun and climate calculations.
        /// The game year starts at the spring equinox.
        /// </summary>
        public double CalendarDayOfYear => BeeMath.Mod(SpringEquinoxCalendarDay - 1 + YearFraction * 365.0, 365.0) + 1;

        public GameClock AddRealSeconds(double seconds) => new GameClock(TotalGameDays + seconds / RealSecondsPerGameDay);

        public override string ToString() =>
            $"Year {Year + 1}, {Season} day {DayOfSeason + 1}, {(int)TimeOfDayHours:00}:{(int)(TimeOfDayHours % 1 * 60):00}";
    }
}
