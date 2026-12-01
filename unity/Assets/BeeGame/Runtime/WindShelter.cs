using System.Collections.Generic;
using UnityEngine;

namespace BeeGame
{
    /// <summary>
    /// Marks an area with less wind (behind a tree, inside a hedge, inside the hive).
    /// Put it on a GameObject with a trigger collider that covers the sheltered area.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class WindShelter : MonoBehaviour
    {
        [Tooltip("0 = no effect, 1 = no wind at all inside.")]
        [Range(0f, 1f)] public float shelter = 0.7f;

        private static readonly List<WindShelter> Active = new List<WindShelter>();
        private Collider _collider;

        private void Awake()
        {
            _collider = GetComponent<Collider>();
            _collider.isTrigger = true;
        }

        private void OnEnable() => Active.Add(this);
        private void OnDisable() => Active.Remove(this);

        /// <summary>Strongest shelter covering this world position (0–1).</summary>
        public static float ShelterAt(Vector3 worldPosition)
        {
            float best = 0f;
            for (int i = 0; i < Active.Count; i++)
            {
                WindShelter s = Active[i];
                if (s.shelter > best && s._collider != null && s._collider.bounds.Contains(worldPosition))
                    best = s.shelter;
            }
            return best;
        }
    }
}
