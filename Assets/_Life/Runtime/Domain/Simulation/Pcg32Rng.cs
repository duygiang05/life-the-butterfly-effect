using System;
using System.Text;

namespace Life.Domain.Simulation
{
    /// <summary>
    /// Stable cross-platform FNV-1a 64-bit hash (never uses string.GetHashCode).
    /// </summary>
    public static class StableHash
    {
        private const ulong FnvOffsetBasis = 14695981039346656037UL;
        private const ulong FnvPrime = 1099511628211UL;

        public static ulong Fnv1a64(string input)
        {
            if (input == null) input = string.Empty;
            byte[] bytes = Encoding.UTF8.GetBytes(input);
            ulong hash = FnvOffsetBasis;
            for (int i = 0; i < bytes.Length; i++)
            {
                hash ^= bytes[i];
                hash *= FnvPrime;
            }
            return hash;
        }

        public static ulong Combine(ulong seed, string streamName)
        {
            return Fnv1a64(seed.ToString() + ":" + (streamName ?? string.Empty));
        }
    }

    /// <summary>
    /// Serializable PCG32 stream state.
    /// </summary>
    public sealed class RngStreamState
    {
        public ulong State;
        public ulong Inc;

        public RngStreamState() { }

        public RngStreamState(ulong state, ulong inc)
        {
            State = state;
            Inc = inc;
        }

        public RngStreamState Clone()
        {
            return new RngStreamState(State, Inc);
        }
    }

    public interface IRng
    {
        uint NextUInt32();
        int NextInt(int minInclusive, int maxExclusive);
        double NextDouble();
        RngStreamState CaptureState();
    }

    /// <summary>
    /// Deterministic PCG32-XSH-RR PRNG with fixed unsigned 64-bit arithmetic.
    /// Version: pcg32-v1. Identical across .NET Framework, .NET Core/8, Mono, and IL2CPP.
    /// </summary>
    public sealed class Pcg32Rng : IRng
    {
        public const string AlgorithmVersion = "pcg32-v1";
        private const ulong Multiplier = 6364136223846793005UL;

        private ulong _state;
        private ulong _inc;

        public Pcg32Rng(ulong initState, ulong initSeq)
        {
            _state = 0UL;
            _inc = (initSeq << 1) | 1UL;
            NextUInt32();
            _state += initState;
            NextUInt32();
        }

        public Pcg32Rng(RngStreamState savedState)
        {
            if (savedState == null) throw new ArgumentNullException("savedState");
            _state = savedState.State;
            _inc = savedState.Inc | 1UL;
        }

        public uint NextUInt32()
        {
            ulong oldState = _state;
            _state = unchecked(oldState * Multiplier + _inc);
            uint xorshifted = (uint)(((oldState >> 18) ^ oldState) >> 27);
            int rot = (int)(oldState >> 59);
            return (xorshifted >> rot) | (xorshifted << ((-rot) & 31));
        }

        public uint NextBounded(uint bound)
        {
            if (bound == 0u) throw new ArgumentOutOfRangeException("bound");
            uint threshold = (uint)((0x100000000UL - bound) % bound);
            while (true)
            {
                uint r = NextUInt32();
                if (r >= threshold)
                {
                    return r % bound;
                }
            }
        }

        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive)
            {
                throw new ArgumentOutOfRangeException("maxExclusive", "maxExclusive must be greater than minInclusive.");
            }
            uint span = (uint)((long)maxExclusive - (long)minInclusive);
            return (int)((long)minInclusive + (long)NextBounded(span));
        }

        public double NextDouble()
        {
            // Divide by 2^32 for [0.0, 1.0)
            return NextUInt32() / 4294967296.0;
        }

        public RngStreamState CaptureState()
        {
            return new RngStreamState(_state, _inc);
        }
    }

    /// <summary>
    /// Four isolated persisted RNG streams as mandated by GDD Section 15.
    /// </summary>
    public sealed class DeterministicRngSet
    {
        public RngStreamState World;
        public RngStreamState Npc;
        public RngStreamState Event;
        public RngStreamState Cosmetic;

        public DeterministicRngSet()
        {
            World = new RngStreamState();
            Npc = new RngStreamState();
            Event = new RngStreamState();
            Cosmetic = new RngStreamState();
        }

        public static DeterministicRngSet CreateFromSeed(ulong seed)
        {
            DeterministicRngSet set = new DeterministicRngSet();
            set.World = new Pcg32Rng(StableHash.Combine(seed, "world"), 1UL).CaptureState();
            set.Npc = new Pcg32Rng(StableHash.Combine(seed, "npc"), 2UL).CaptureState();
            set.Event = new Pcg32Rng(StableHash.Combine(seed, "event"), 3UL).CaptureState();
            set.Cosmetic = new Pcg32Rng(StableHash.Combine(seed, "cosmetic"), 4UL).CaptureState();
            return set;
        }

        public Pcg32Rng OpenWorld() { return new Pcg32Rng(World); }
        public Pcg32Rng OpenNpc() { return new Pcg32Rng(Npc); }
        public Pcg32Rng OpenEvent() { return new Pcg32Rng(Event); }
        public Pcg32Rng OpenCosmetic() { return new Pcg32Rng(Cosmetic); }

        public DeterministicRngSet Clone()
        {
            DeterministicRngSet copy = new DeterministicRngSet();
            copy.World = World != null ? World.Clone() : new RngStreamState();
            copy.Npc = Npc != null ? Npc.Clone() : new RngStreamState();
            copy.Event = Event != null ? Event.Clone() : new RngStreamState();
            copy.Cosmetic = Cosmetic != null ? Cosmetic.Clone() : new RngStreamState();
            return copy;
        }
    }
}
