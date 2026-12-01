using BeeGame.Core;
using UnityEngine;

namespace BeeGame
{
    /// <summary>
    /// Visual wing motion. Real wings beat ~230 times per second (far faster than any screen),
    /// so this shows a fast blur-like flap while flying, a fast shiver while warming up
    /// (real bees shiver with wings folded, but a small tremble helps players see it), and still wings at rest.
    /// </summary>
    public sealed class BeeWings : MonoBehaviour
    {
        public BeeController bee;
        public Transform leftWing;
        public Transform rightWing;
        [Tooltip("Flap amplitude in degrees.")]
        public float flapAmplitude = 55f;
        [Tooltip("Visible flaps per second (a fraction of the real 230 Hz).")]
        public float flapRate = 28f;

        private Quaternion _leftRest;
        private Quaternion _rightRest;

        private void Awake()
        {
            if (bee == null) bee = GetComponentInParent<BeeController>();
            if (leftWing != null) _leftRest = leftWing.localRotation;
            if (rightWing != null) _rightRest = rightWing.localRotation;
        }

        private void Update()
        {
            if (bee == null || bee.Simulation == null || leftWing == null || rightWing == null) return;

            float angle = 0f;
            switch (bee.Simulation.Flight.Mode)
            {
                case FlightMode.Flying:
                    angle = Mathf.Sin(Time.time * flapRate * 2f * Mathf.PI) * flapAmplitude;
                    break;
                case FlightMode.WarmingUp:
                    angle = Mathf.Sin(Time.time * 60f * 2f * Mathf.PI) * 3f;
                    break;
                case FlightMode.Falling:
                    angle = Mathf.Sin(Time.time * 8f * 2f * Mathf.PI) * 20f;
                    break;
            }

            leftWing.localRotation = _leftRest * Quaternion.Euler(0f, 0f, angle);
            rightWing.localRotation = _rightRest * Quaternion.Euler(0f, 0f, -angle);
        }
    }
}
