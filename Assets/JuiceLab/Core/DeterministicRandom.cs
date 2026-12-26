namespace JuiceLab.Core
{
    /// <summary>A small seeded random (xorshift32). The same seed always gives the same board, so tests can replay a game.</summary>
    public sealed class DeterministicRandom
    {
        uint state;

        public DeterministicRandom(int seed) => state = seed == 0 ? 0x9E3779B9u : (uint)seed;

        public uint NextUInt()
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return state;
        }

        /// <summary>A whole number from 0 up to, but not including, max.</summary>
        public int Range(int max) => max <= 0 ? 0 : (int)(NextUInt() % (uint)max);

        /// <summary>A number from 0 to 1.</summary>
        public float Value() => (NextUInt() & 0xFFFFFF) / (float)0x1000000;
    }
}
