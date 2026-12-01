using BeeGame.Core;
using UnityEngine;

namespace BeeGame
{
    /// <summary>
    /// Points a directional light from the real sun position and sets light colour and
    /// strength by sun height (warm low sun at dawn and dusk, dim blue night).
    /// </summary>
    [RequireComponent(typeof(Light))]
    public sealed class SunLight : MonoBehaviour
    {
        [Min(0f)] public float noonIntensity = 1.3f;
        [Min(0f)] public float nightIntensity = 0.04f;
        public Color highSunColor = new Color(1f, 0.97f, 0.92f);
        public Color lowSunColor = new Color(1f, 0.62f, 0.35f);
        public Color nightColor = new Color(0.45f, 0.55f, 0.85f);
        [Tooltip("Ambient light strength at noon and at night.")]
        public Vector2 ambientNoonNight = new Vector2(1f, 0.08f);

        private Light _light;

        private void Awake()
        {
            _light = GetComponent<Light>();
            _light.type = LightType.Directional;
        }

        private void LateUpdate()
        {
            WorldEnvironment env = WorldEnvironment.Instance;
            if (env == null) return;

            SunPosition sun = env.Sun;
            float el = sun.ElevationDeg;

            if (el > -2f)
            {
                // Light travels from the sun toward the ground.
                Vector3 toSun = WorldScale.ToVector3(sun.Direction);
                transform.rotation = Quaternion.LookRotation(-toSun, Vector3.up);
            }
            else
            {
                // Night: a soft "moon" light from high in the south.
                transform.rotation = Quaternion.Euler(60f, 180f, 0f);
            }

            float day = Mathf.Clamp01(Mathf.InverseLerp(-4f, 6f, el));
            float height = Mathf.Clamp01(Mathf.Sin(Mathf.Max(0f, el) * Mathf.Deg2Rad));
            _light.intensity = Mathf.Lerp(nightIntensity, noonIntensity * Mathf.Lerp(0.35f, 1f, height), day);
            Color sunColor = Color.Lerp(lowSunColor, highSunColor, Mathf.Clamp01(el / 25f));
            _light.color = Color.Lerp(nightColor, sunColor, day);

            RenderSettings.ambientIntensity = Mathf.Lerp(ambientNoonNight.y, ambientNoonNight.x, day * Mathf.Lerp(0.5f, 1f, height));
        }
    }
}
