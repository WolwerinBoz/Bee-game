using BeeGame.Core;
using UnityEngine;

namespace BeeGame
{
    /// <summary>
    /// World clock, sun, air temperature and wind for the scene.
    /// Phase 1 runs the clock locally from a start time; later the clock comes from the
    /// shared world epoch on the server (design section 36).
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class WorldEnvironment : MonoBehaviour
    {
        public static WorldEnvironment Instance { get; private set; }

        [Header("Clock")]
        [Tooltip("Season of the game year to start in.")]
        public Season startSeason = Season.Spring;
        [Tooltip("Day within the season (0–83).")]
        [Range(0, GameClock.GameDaysPerSeason - 1)] public int startDayOfSeason = 20;
        [Tooltip("Hour of the game day to start at (0–24).")]
        [Range(0f, 24f)] public float startHour = 9f;
        [Tooltip("1 = real game speed (1 game day = 2 real hours). Raise it to test day/night quickly.")]
        [Min(0f)] public float timeScale = 1f;

        [Header("Location")]
        [Range(-66f, 66f)] public float latitude = 50f;

        [Header("Climate")]
        public int climateSeed = 1;
        [Tooltip("Shifts all temperatures, e.g. to test cold mornings.")]
        public float temperatureOffsetC = 0f;

        [Header("Wind")]
        public int windSeed = 7;
        [Min(0f)] public float windBaseSpeed = 2.5f;
        [Range(0f, 1f)] public float gustiness = 0.5f;

        private ClimateModel _climate;
        private WindModel _wind;
        private double _startTotalDays;
        private double _elapsedRealSeconds;

        public GameClock Clock { get; private set; }
        public SunPosition Sun { get; private set; }
        public float AirTemperatureC { get; private set; }

        private void Awake()
        {
            Instance = this;
            _climate = new ClimateModel(climateSeed);
            _wind = new WindModel(windSeed);
            _startTotalDays = (int)startSeason * GameClock.GameDaysPerSeason + startDayOfSeason + startHour / 24.0;
            Refresh();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            _elapsedRealSeconds += Time.deltaTime * timeScale;
            Refresh();
        }

        private void Refresh()
        {
            _wind.BaseSpeed = windBaseSpeed;
            _wind.Gustiness = gustiness;
            Clock = new GameClock(_startTotalDays + _elapsedRealSeconds / GameClock.RealSecondsPerGameDay);
            Sun = SunCalculator.Compute(latitude, Clock);
            AirTemperatureC = _climate.AirTemperatureC(Clock) + temperatureOffsetC;
        }

        /// <summary>Wind in m/s at a Unity world position, including shelter.</summary>
        public Vec3 WindAt(Vector3 worldPosition)
        {
            if (_wind == null) return Vec3.Zero;
            float shelter = WindShelter.ShelterAt(worldPosition);
            // Gusts use real time so they look natural at any test time scale.
            return _wind.Sample(WorldScale.ToSim(worldPosition), Time.timeAsDouble, shelter);
        }

        /// <summary>Air temperature at a position. Phase 1: same everywhere outside.</summary>
        public float AirTemperatureAt(Vector3 worldPosition) => AirTemperatureC;
    }
}
