// Copyright (c) 2026 Lucasoft Arts.
using System;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// Deterministic, platform-independent PCG32 random generator.
    ///
    /// Every generator feature draws from its own stream (<see cref = "ForFeature"/>), keyed by the
    /// character seed and a feature name. Adding a new feature, or changing how many numbers one
    /// feature consumes, therefore never changes the results of the other features for the same seed.
    /// Only integer arithmetic is used, so the same seed gives the same choices on every platform.
    /// </summary>
    public sealed class ForgeRandom
    {
        private ulong _state;
        private readonly ulong _increment;
        public ForgeRandom(ulong seed, ulong stream = 0x9E3779B97F4A7C15UL)
        {
            _increment = (stream << 1) | 1UL;
            _state = 0UL;
            NextUInt();
            _state += seed;
            NextUInt();
        }

        /// <summary>Independent stream for one feature of one character ("hair", "outfit", ...).</summary>
        public static ForgeRandom ForFeature(int seed, string feature)
        {
            return new ForgeRandom(SplitMix((ulong)(uint)seed), HashString(feature));
        }

        public uint NextUInt()
        {
            ulong old = _state;
            _state = unchecked(old * 6364136223846793005UL + _increment);
            uint xorShifted = (uint)(((old >> 18) ^ old) >> 27);
            int rotation = (int)(old >> 59);
            return (xorShifted >> rotation) | (xorShifted << ((-rotation) & 31));
        }

        /// <summary>Unbiased integer in [minInclusive, maxInclusive].</summary>
        public int Range(int minInclusive, int maxInclusive)
        {
            if (maxInclusive < minInclusive)
                throw new ArgumentException("max < min");
            uint span = unchecked((uint)(maxInclusive - minInclusive) + 1U);
            if (span == 0U)
                return unchecked((int)NextUInt()); // full 32-bit range
            uint threshold = unchecked(0U - span) % span;
            while (true)
            {
                uint value = NextUInt();
                if (value >= threshold)
                    return minInclusive + (int)(value % span);
            }
        }

        /// <summary>True with the given probability in percent (0..100).</summary>
        public bool Chance(int percent) => Range(0, 99) < percent;
        public T Pick<T>(T[] items)
        {
            if (items == null || items.Length == 0)
                throw new ArgumentException("Nothing to pick from.");
            return items[Range(0, items.Length - 1)];
        }

        /// <summary>Picks an index with probability proportional to its (non-negative integer) weight.</summary>
        public int PickWeighted(int[] weights)
        {
            int total = 0;
            for (int i = 0; i < weights.Length; i++)
                total += Math.Max(0, weights[i]);
            if (total <= 0)
                return 0;
            int roll = Range(0, total - 1);
            for (int i = 0; i < weights.Length; i++)
            {
                int w = Math.Max(0, weights[i]);
                if (roll < w)
                    return i;
                roll -= w;
            }

            return weights.Length - 1;
        }

        private static ulong SplitMix(ulong x)
        {
            unchecked
            {
                x += 0x9E3779B97F4A7C15UL;
                x = (x ^ (x >> 30)) * 0xBF58476D1CE4E5B9UL;
                x = (x ^ (x >> 27)) * 0x94D049BB133111EBUL;
                return x ^ (x >> 31);
            }
        }

        /// <summary>FNV-1a over UTF-16 code units: stable across runtimes (unlike string.GetHashCode).</summary>
        private static ulong HashString(string text)
        {
            unchecked
            {
                ulong hash = 14695981039346656037UL;
                for (int i = 0; i < text.Length; i++)
                {
                    hash ^= text[i];
                    hash *= 1099511628211UL;
                }

                return hash;
            }
        }
    }
}
