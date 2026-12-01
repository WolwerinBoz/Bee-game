using BeeGame.Core;
using UnityEngine;

namespace BeeGame
{
    /// <summary>
    /// Connects one simulated bee (<see cref="BeeSimulation"/>) to the Unity scene:
    /// reads input, wind and temperature, steps the simulation, and handles collisions,
    /// landing and take-off against scene colliders. The bee itself has no collider;
    /// it uses sphere casts so tiny sizes stay stable.
    /// </summary>
    [RequireComponent(typeof(BeeInput))]
    public sealed class BeeController : MonoBehaviour
    {
        [Header("Body")]
        [Tooltip("Collision radius of the bee in metres (~6 mm).")]
        [Min(0.001f)] public float radiusMeters = 0.006f;
        public LayerMask collisionMask = ~0;

        [Header("Start state")]
        [Tooltip("Thorax temperature at start. 35 °C = just left the warm hive.")]
        public float startThoraxC = BeeConstants.HiveBroodTempC;
        [Tooltip("Honey taken as fuel when leaving the hive (mg of sugar).")]
        [Min(0f)] public float startFuelSugarMg = 3f;

        [Header("Visual")]
        [Tooltip("Max bank angle when turning (degrees).")]
        public float maxBank = 35f;
        [Tooltip("Max pitch angle when climbing/descending (degrees).")]
        public float maxPitch = 25f;

        public BeeSimulation Simulation { get; private set; }
        public Vector3 SurfaceNormal { get; private set; } = Vector3.up;
        public Landable LandedOn { get; private set; }
        public Vec3 CurrentWind { get; private set; }
        public float CurrentAirTempC { get; private set; }

        private BeeInput _input;
        private float _bank;
        private const float Skin = 0.0005f; // metres kept between bee and surfaces

        private void Awake()
        {
            _input = GetComponent<BeeInput>();
            float heading = transform.eulerAngles.y * Mathf.Deg2Rad;
            Simulation = new BeeSimulation(WorldScale.ToSim(transform.position), heading, startThoraxC, startFuelSugarMg);
            SnapToGroundIfLanded();
        }

        private void SnapToGroundIfLanded()
        {
            float r = WorldScale.Meters(radiusMeters);
            if (Physics.SphereCast(transform.position + Vector3.up * r * 4f, r, Vector3.down, out RaycastHit hit,
                    WorldScale.Meters(2f), collisionMask, QueryTriggerInteraction.Ignore))
            {
                LandOn(hit);
            }
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            WorldEnvironment env = WorldEnvironment.Instance;
            CurrentWind = env != null ? env.WindAt(transform.position) : Vec3.Zero;
            CurrentAirTempC = env != null ? env.AirTemperatureAt(transform.position) : 20f;

            BeeSimulation sim = Simulation;
            FlightMode before = sim.Flight.Mode;
            Vec3 startPos = sim.Flight.Position;

            sim.Step(dt, _input.Current, CurrentWind, CurrentAirTempC);

            if (before != FlightMode.Flying && before != FlightMode.Falling && sim.Flight.Mode == FlightMode.Flying)
            {
                // Take off away from the surface we were standing on.
                sim.Flight.Velocity = WorldScale.ToVec3(SurfaceNormal * 0.5f);
                LandedOn = null;
            }

            if (sim.Flight.IsAirborne)
            {
                MoveWithCollisions(startPos, sim.Flight.Position);
            }
            else
            {
                sim.Flight.Position = startPos;
            }

            ApplyTransform(dt);
        }

        private void MoveWithCollisions(Vec3 fromSim, Vec3 toSim)
        {
            Vector3 from = WorldScale.ToWorld(fromSim);
            Vector3 to = WorldScale.ToWorld(toSim);
            float r = WorldScale.Meters(radiusMeters);
            float skin = WorldScale.Meters(Skin);

            Vector3 pos = from;
            Vector3 remaining = to - from;

            for (int i = 0; i < 3 && remaining.sqrMagnitude > 1e-10f; i++)
            {
                float dist = remaining.magnitude;
                Vector3 dir = remaining / dist;
                if (!Physics.SphereCast(pos, r, dir, out RaycastHit hit, dist + skin, collisionMask, QueryTriggerInteraction.Ignore))
                {
                    pos += remaining;
                    break;
                }

                float travel = Mathf.Max(0f, hit.distance - skin);
                pos += dir * travel;

                if (ShouldLand(hit))
                {
                    Simulation.Flight.Position = WorldScale.ToSim(pos);
                    LandOn(hit);
                    return;
                }

                // Slide along the surface.
                Simulation.Flight.ResolveContact(WorldScale.ToVec3(hit.normal));
                remaining = Vector3.ProjectOnPlane(remaining - dir * travel, hit.normal);
            }

            Simulation.Flight.Position = WorldScale.ToSim(pos);
        }

        private bool ShouldLand(RaycastHit hit)
        {
            FlightModel f = Simulation.Flight;
            if (f.Mode == FlightMode.Falling) return true;      // no lift: drops onto whatever is below
            if (!_input.WantsToFly) return true;               // player chose to land
            // Slow, gentle contact with a surface facing upward also lands (like touching down on a petal).
            return f.GroundSpeed < 0.6f && Vector3.Dot(hit.normal, Vector3.up) > 0.5f;
        }

        private void LandOn(RaycastHit hit)
        {
            float r = WorldScale.Meters(radiusMeters);
            SurfaceNormal = hit.normal;
            LandedOn = hit.collider.GetComponentInParent<Landable>();
            Vector3 rest = hit.point + hit.normal * (r + WorldScale.Meters(Skin));
            Simulation.Flight.Land(WorldScale.ToSim(rest));
            _input.SetWantsToFly(false);
        }

        private void ApplyTransform(float dt)
        {
            FlightModel f = Simulation.Flight;
            transform.position = WorldScale.ToWorld(f.Position);
            Vector3 forward = WorldScale.ToVector3(Vec3.FromHeading(f.Heading));

            if (f.IsAirborne)
            {
                float targetBank = -_input.Current.Turn * maxBank;
                _bank = Mathf.Lerp(_bank, targetBank, 1f - Mathf.Exp(-6f * dt));
                float pitch = -Mathf.Clamp(f.ClimbRate / BeeConstants.MaxClimbRate, -1f, 1f) * maxPitch;
                transform.rotation = Quaternion.LookRotation(forward, Vector3.up)
                                     * Quaternion.Euler(pitch, 0f, _bank);
            }
            else
            {
                _bank = 0f;
                Vector3 onSurface = Vector3.ProjectOnPlane(forward, SurfaceNormal);
                if (onSurface.sqrMagnitude < 1e-6f) onSurface = Vector3.ProjectOnPlane(Vector3.forward, SurfaceNormal);
                transform.rotation = Quaternion.LookRotation(onSurface.normalized, SurfaceNormal);
            }
        }
    }
}
