using System;

namespace SandboxStartCustomization.Core
{
    /// <summary>
    /// Deterministic random numbers (SplitMix64) from a seed, so a plan depends only on its inputs.
    /// The shell passes a seed derived from the campaign seed.
    /// </summary>
    public sealed class SeededRandom
    {
        private ulong _state;

        public SeededRandom(uint seed)
        {
            _state = seed;
        }

        /// <summary>A whole number from <paramref name="minInclusive"/> to <paramref name="maxInclusive"/>, both included.</summary>
        public int Next(int minInclusive, int maxInclusive)
        {
            if (maxInclusive < minInclusive)
            {
                throw new ArgumentOutOfRangeException(nameof(maxInclusive), "maxInclusive is below minInclusive.");
            }

            ulong span = (ulong)((long)maxInclusive - minInclusive + 1);
            return (int)(minInclusive + (long)(NextULong() % span));
        }

        public bool NextBool()
        {
            return (NextULong() & 1UL) == 1UL;
        }

        private ulong NextULong()
        {
            _state += 0x9E3779B97F4A7C15UL;
            ulong z = _state;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }
    }
}
