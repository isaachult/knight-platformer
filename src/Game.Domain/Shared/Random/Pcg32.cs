namespace Game.Domain.Shared.Random;

/// <summary>
/// PCG32 (PCG-XSH-RR, 64-bit state, 32-bit output) by Melissa O'Neill, https://www.pcg-random.org/,
/// ported from <c>pcg32_srandom_r</c> / <c>pcg32_random_r</c> in the reference "pcg-c-basic" code.
/// </summary>
/// <remarks>
/// Why PCG32 (decision 0008 allows PCG32 or xoshiro128**): it has a published reference
/// implementation and test vector (pcg32-demo, seed 42, sequence 54) that our tests check against;
/// the state is two 64-bit numbers, so it is trivial to serialise later; and its stream selector
/// (the odd increment) gives each derived stream its own sequence, not just its own starting point.
/// It is small, fast and passes TestU01 BigCrush. Not cryptographic. Arithmetic is <c>unchecked</c> (wrapping).
/// Changing it changes every seed: bump <see cref="SeedFormatVersion.Current"/>.
/// </remarks>
public sealed class Pcg32
{
    private const ulong Multiplier = 6364136223846793005UL;

    private ulong _state;
    private readonly ulong _increment;

    /// <summary>Seeds like <c>pcg32_srandom_r(initState, initSequence)</c>.</summary>
    /// <param name="initState">The starting state.</param>
    /// <param name="initSequence">Selects the stream; only the low 63 bits matter.</param>
    public Pcg32(ulong initState, ulong initSequence)
    {
        _state = 0;
        _increment = (initSequence << 1) | 1UL;
        _ = NextUInt();
        _state = unchecked(_state + initState);
        _ = NextUInt();
    }

    /// <summary>The next 32 uniformly distributed bits.</summary>
    public uint NextUInt()
    {
        // Wrapping arithmetic and truncating casts are part of the algorithm.
        unchecked
        {
            var old = _state;
            _state = (old * Multiplier) + _increment;
            var xorShifted = (uint)(((old >> 18) ^ old) >> 27);
            var rotation = (int)(old >> 59);
            return (xorShifted >> rotation) | (xorShifted << (-rotation & 31));
        }
    }
}
