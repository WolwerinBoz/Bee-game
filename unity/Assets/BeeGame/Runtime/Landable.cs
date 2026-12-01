using UnityEngine;

namespace BeeGame
{
    public enum SurfaceKind
    {
        Ground,
        Flower,
        Plant,
        Bark,
        Rock,
        Water,
        Hive
    }

    /// <summary>
    /// Tells the bee what kind of surface it landed on. Any collider can be landed on;
    /// this component only adds the surface type (flowers become foraging spots in step 4).
    /// </summary>
    public sealed class Landable : MonoBehaviour
    {
        public SurfaceKind kind = SurfaceKind.Ground;
    }
}
