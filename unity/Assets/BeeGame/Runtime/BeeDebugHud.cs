using BeeGame.Core;
using UnityEngine;

namespace BeeGame
{
    /// <summary>
    /// Prototype debug panel for tuning flight on a real phone. Not the final HUD
    /// (the final game shows almost no numbers – design sections 3 and 21).
    /// </summary>
    public sealed class BeeDebugHud : MonoBehaviour
    {
        public BeeController bee;
        public bool visible = true;

        private GUIStyle _label;
        private GUIStyle _barBack;
        private Texture2D _white;

        private void Awake()
        {
            if (bee == null) bee = GetComponent<BeeController>();
        }

        private void EnsureStyles(float scale)
        {
            if (_white == null)
            {
                _white = new Texture2D(1, 1);
                _white.SetPixel(0, 0, Color.white);
                _white.Apply();
            }
            if (_label == null) _label = new GUIStyle(GUI.skin.label);
            _label.fontSize = Mathf.RoundToInt(14 * scale);
            _label.normal.textColor = Color.white;
            if (_barBack == null) _barBack = new GUIStyle(GUI.skin.box);
        }

        private void OnGUI()
        {
            if (!visible || bee == null || bee.Simulation == null) return;
            float scale = Mathf.Max(1f, Screen.height / 720f);
            EnsureStyles(scale);

            BeeSimulation s = bee.Simulation;
            FlightModel f = s.Flight;
            WorldEnvironment env = WorldEnvironment.Instance;

            float x = 10 * scale, y = 10 * scale, w = 300 * scale, line = 20 * scale;
            GUI.Box(new Rect(x - 5 * scale, y - 5 * scale, w + 10 * scale, line * 14 + 10 * scale), GUIContent.none);

            Bar(new Rect(x, y, w, line * 0.8f), s.Energy01, new Color(1f, 0.8f, 0.1f), $"Energy  {s.TotalSugarMg:0.00} mg sugar  (~{FormatTime(s.FlightSecondsLeft)} flight)");
            y += line;
            Bar(new Rect(x, y, w, line * 0.8f), s.Crop.Fill01, new Color(0.9f, 0.6f, 0.1f), $"Crop  {s.Crop.NectarMg:0.0}/{s.Crop.CapacityMg:0} mg  ({s.Crop.SugarFraction * 100f:0}% sugar)");
            y += line;
            Bar(new Rect(x, y, w, line * 0.8f), s.PollenMg / BeeConstants.PollenCapacityMg, new Color(1f, 0.55f, 0.1f), $"Pollen  {s.PollenMg:0.0}/{BeeConstants.PollenCapacityMg:0} mg");
            y += line * 1.2f;

            float thoraxT = Mathf.InverseLerp(5f, 45f, s.Thorax.TemperatureC);
            Color thoraxColor = s.Thorax.CanTakeOff ? new Color(0.9f, 0.3f, 0.2f) : new Color(0.3f, 0.5f, 1f);
            Bar(new Rect(x, y, w, line * 0.8f), thoraxT, thoraxColor, $"Flight muscles  {s.Thorax.TemperatureC:0.0} °C  (take-off ≥ {BeeConstants.MinTakeoffThoraxC:0})");
            y += line * 1.2f;

            Label(ref y, x, w, line, $"Mode: {f.Mode}{(s.IsExhausted ? "  (OUT OF ENERGY)" : "")}{(s.Thorax.IsInChillComa ? "  (CHILL COMA)" : "")}");
            Label(ref y, x, w, line, $"Speed: {f.GroundSpeed * 3.6f:0.0} km/h ground, {f.AirSpeed * 3.6f:0.0} km/h air, climb {f.ClimbRate:0.0} m/s");
            Label(ref y, x, w, line, $"Load: {s.LoadMg:0.0} mg  (max speed {FlightModel.MaxSpeedFor(s.LoadMg) * 3.6f:0} km/h)");
            Label(ref y, x, w, line, $"Power: {s.CurrentPowerW * 1000f:0.0} mW   Burned: {s.SugarBurnedMg:0.00} mg");
            Vec3 wind = bee.CurrentWind;
            Label(ref y, x, w, line, $"Wind: {wind.HorizontalLength * 3.6f:0.0} km/h   Air: {bee.CurrentAirTempC:0.0} °C");
            Label(ref y, x, w, line, $"On: {(bee.LandedOn != null ? bee.LandedOn.kind.ToString() : (f.IsAirborne ? "-" : "surface"))}   Height: {f.Position.Y:0.00} m");
            if (env != null)
            {
                Label(ref y, x, w, line, env.Clock.ToString());
                Label(ref y, x, w, line, $"Sun: {env.Sun.ElevationDeg:0}° high, {env.Sun.AzimuthDeg:0}° compass");
            }
        }

        private void Label(ref float y, float x, float w, float line, string text)
        {
            GUI.Label(new Rect(x, y, w, line), text, _label);
            y += line;
        }

        private void Bar(Rect r, float value01, Color color, string text)
        {
            Color old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.5f);
            GUI.DrawTexture(r, _white);
            GUI.color = color;
            GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(value01), r.height), _white);
            GUI.color = old;
            GUI.Label(new Rect(r.x + 4, r.y - 2, r.width, r.height + 4), text, _label);
        }

        private static string FormatTime(float seconds)
        {
            if (float.IsInfinity(seconds) || seconds > 99 * 3600) return "∞";
            int m = Mathf.FloorToInt(seconds / 60f);
            return m >= 60 ? $"{m / 60}h {m % 60:00}m" : $"{m}m {Mathf.FloorToInt(seconds % 60):00}s";
        }
    }
}
