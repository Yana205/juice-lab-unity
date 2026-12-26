using System;

namespace JuiceLab.Core
{
    /// <summary>How many particles may be alive at once. An effect asks before it bursts and gets what is left.</summary>
    public sealed class ParticleBudget
    {
        public int Max { get; }

        public ParticleBudget(int max) => Max = Math.Max(0, max);

        /// <summary>How many of the requested particles may start, given how many are alive now.</summary>
        public int Grant(int requested, int alive) => Math.Max(0, Math.Min(requested, Max - Math.Max(0, alive)));
    }
}
