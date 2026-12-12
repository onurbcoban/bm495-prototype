using System;

namespace Evo.Core
{
    public sealed class Rng
    {
        private ulong _state;

        public Rng(ulong seed)
        {
            _state = seed;
        }

        public ulong NextULong()
        {
            unchecked
            {
                _state += 0x9E3779B97F4A7C15UL;
                ulong z = _state;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }

        public double NextDouble()
        {
            return (NextULong() >> 11) * (1.0 / (1UL << 53));
        }

        public int NextInt(int maxExclusive)
        {
            if (maxExclusive <= 0)
                throw new ArgumentOutOfRangeException(nameof(maxExclusive), maxExclusive, "Must be positive.");

            return (int)(NextDouble() * maxExclusive);
        }

        public float Range(float min, float max)
        {
            // Interpolating in double keeps the float rounding inside [min, max].
            return (float)(min + ((double)max - min) * NextDouble());
        }

        public double NextGaussian()
        {
            double radius = Math.Sqrt(-2.0 * Math.Log(1.0 - NextDouble()));
            return radius * Math.Cos(2.0 * Math.PI * NextDouble());
        }
    }
}
