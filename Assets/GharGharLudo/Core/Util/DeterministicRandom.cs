namespace GharGharLudo.Core
{
    /// <summary>
    /// Small seeded generator (xorshift64*). Dice rolls and computer choices replay exactly from a seed,
    /// and the state can be saved with a match so a resumed game keeps the same dice sequence.
    /// </summary>
    public sealed class DeterministicRandom
    {
        ulong _state;

        public DeterministicRandom(ulong seed) { _state = seed == 0 ? 0x9E3779B97F4A7C15UL : seed; }

        /// <summary>Raw generator state, for saving and restoring a match.</summary>
        public ulong State { get => _state; set => _state = value == 0 ? 0x9E3779B97F4A7C15UL : value; }

        public ulong NextULong()
        {
            _state ^= _state >> 12;
            _state ^= _state << 25;
            _state ^= _state >> 27;
            return _state * 2685821657736338717UL;
        }

        /// <summary>Uniform in [0, 1).</summary>
        public double NextDouble() => (NextULong() >> 11) * (1.0 / 9007199254740992.0);

        /// <summary>Uniform integer in [0, maxExclusive), without modulo bias.</summary>
        public int Next(int maxExclusive)
        {
            if (maxExclusive <= 1) return 0;
            ulong n = (ulong)maxExclusive;
            ulong limit = ulong.MaxValue - (ulong.MaxValue % n);
            ulong v;
            do v = NextULong(); while (v >= limit);
            return (int)(v % n);
        }

        /// <summary>A fair six-sided die: 1 to 6.</summary>
        public int RollDie() => Next(6) + 1;
    }
}
