using BeeGame.Core;
using UnityEngine;

namespace BeeGame
{
    /// <summary>
    /// Chase camera at bee scale. Stays behind and slightly above the bee, avoids passing
    /// through plants and the ground, and keeps a very small near clip plane for macro views.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class BeeCamera : MonoBehaviour
    {
        public BeeController target;
        [Tooltip("Distance behind the bee in metres.")]
        public float distanceMeters = 0.09f;
        [Tooltip("Height above the bee in metres.")]
        public float heightMeters = 0.025f;
        [Tooltip("Point the camera looks at, ahead of the bee, in metres.")]
        public float lookAheadMeters = 0.03f;
        [Min(0.1f)] public float followSharpness = 7f;
        [Min(0.1f)] public float rotateSharpness = 10f;
        public LayerMask obstacleMask = ~0;

        private void Start()
        {
            Camera cam = GetComponent<Camera>();
            cam.nearClipPlane = 0.01f;
            cam.farClipPlane = 1500f; // 150 m at bee scale
            if (target != null) SnapToTarget();
        }

        private void SnapToTarget()
        {
            Desired(out Vector3 pos, out Quaternion rot);
            transform.SetPositionAndRotation(pos, rot);
        }

        private void LateUpdate()
        {
            if (target == null) return;
            Desired(out Vector3 pos, out Quaternion rot);
            float dt = Time.deltaTime;
            transform.position = Vector3.Lerp(transform.position, pos, 1f - Mathf.Exp(-followSharpness * dt));
            transform.rotation = Quaternion.Slerp(transform.rotation, rot, 1f - Mathf.Exp(-rotateSharpness * dt));
        }

        private void Desired(out Vector3 position, out Quaternion rotation)
        {
            Vector3 bee = target.transform.position;
            float heading = target.Simulation != null ? target.Simulation.Flight.Heading : target.transform.eulerAngles.y * Mathf.Deg2Rad;
            Vector3 forward = WorldScale.ToVector3(Vec3.FromHeading(heading));

            Vector3 wanted = bee - forward * WorldScale.Meters(distanceMeters) + Vector3.up * WorldScale.Meters(heightMeters);
            Vector3 toWanted = wanted - bee;
            float probe = WorldScale.Meters(0.004f);
            if (Physics.SphereCast(bee, probe, toWanted.normalized, out RaycastHit hit, toWanted.magnitude, obstacleMask, QueryTriggerInteraction.Ignore))
                wanted = bee + toWanted.normalized * Mathf.Max(probe, hit.distance - probe);

            Vector3 lookAt = bee + forward * WorldScale.Meters(lookAheadMeters);
            position = wanted;
            rotation = Quaternion.LookRotation(lookAt - wanted, Vector3.up);
        }
    }
}
