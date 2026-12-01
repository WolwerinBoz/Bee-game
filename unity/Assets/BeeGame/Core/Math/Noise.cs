using System;

namespace BeeGame.Core
{
    /// <summary>
    /// Deterministic value noise (same seed + same input = same output on every device and on the server).
    /// Output range is [0, 1].
    /// </summary>
    public sealed class Noise
    {
        private readonly uint _seed;

        public Noise(int seed)
        {
            _seed = (uint)seed * 0x9E3779B9u + 0x85EBCA6Bu;
        }

        private float Hash(int x, int y, int z)
        {
            unchecked
            {
                uint h = _seed;
                h ^= (uint)x * 0x27D4EB2Du;
                h = (h << 13) | (h >> 19);
                h ^= (uint)y * 0x165667B1u;
                h = (h << 11) | (h >> 21);
                h ^= (uint)z * 0x85EBCA77u;
                h ^= h >> 15;
                h *= 0x2C1B3C6Du;
                h ^= h >> 12;
                h *= 0x297A2D39u;
                h ^= h >> 15;
                return (h & 0x00FFFFFFu) / 16777215f;
            }
        }

        public float Sample1D(double x) => Sample3D(x, 0.5, 0.5);

        public float Sample3D(double x, double y, double z)
        {
            int x0 = (int)Math.Floor(x), y0 = (int)Math.Floor(y), z0 = (int)Math.Floor(z);
            float tx = BeeMath.SmoothStep((float)(x - x0));
            float ty = BeeMath.SmoothStep((float)(y - y0));
            float tz = BeeMath.SmoothStep((float)(z - z0));

            float c000 = Hash(x0, y0, z0), c100 = Hash(x0 + 1, y0, z0);
            float c010 = Hash(x0, y0 + 1, z0), c110 = Hash(x0 + 1, y0 + 1, z0);
            float c001 = Hash(x0, y0, z0 + 1), c101 = Hash(x0 + 1, y0, z0 + 1);
            float c011 = Hash(x0, y0 + 1, z0 + 1), c111 = Hash(x0 + 1, y0 + 1, z0 + 1);

            float x00 = c000 + (c100 - c000) * tx, x10 = c010 + (c110 - c010) * tx;
            float x01 = c001 + (c101 - c001) * tx, x11 = c011 + (c111 - c011) * tx;
            float y0v = x00 + (x10 - x00) * ty, y1v = x01 + (x11 - x01) * ty;
            return y0v + (y1v - y0v) * tz;
        }
    }
}
