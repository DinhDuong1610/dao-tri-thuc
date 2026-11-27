using System;

namespace DaoTriThuc.Domain.Common
{
    /// <summary>A deterministic xorshift32 generator with shifts 13, 17 and 5.</summary>
    public sealed class XorShift32Random : IRandom
    {
        private uint _state;

        /// <summary>Zero seeds use 1 because the all-zero state cannot advance.</summary>
        public XorShift32Random(uint seed)
        {
            _state = seed == 0 ? 1u : seed;
        }

        public uint NextUInt()
        {
            uint value = _state;
            value ^= value << 13;
            value ^= value >> 17;
            value ^= value << 5;
            _state = value;
            return value;
        }

        /// <summary>Returns a value in [minInclusive, maxExclusive) using rejection sampling.</summary>
        public int Next(int minInclusive, int maxExclusive)
        {
            if (minInclusive >= maxExclusive)
            {
                throw new ArgumentOutOfRangeException(nameof(maxExclusive),
                    "The upper bound must be greater than the lower bound.");
            }

            uint range = (uint)((long)maxExclusive - minInclusive);
            // xorshift32 visits 1..uint.MaxValue; shift to a zero-based sample space.
            ulong sampleCount = uint.MaxValue;
            ulong limit = sampleCount - sampleCount % range;
            uint sample;
            do
            {
                sample = NextUInt() - 1u;
            }
            while (sample >= limit);

            return (int)(minInclusive + (long)(sample % range));
        }
    }
}
