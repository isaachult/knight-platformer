namespace Game.Domain.Shared.Random;

/// <summary>
/// SplitMix64 (Steele, Lea and Flood, "Fast splittable pseudorandom number generators", OOPSLA 2014;
/// reference C code by Sebastiano Vigna, https://prng.di.unimi.it/splitmix64.c).
/// Used only to derive seeds and to hash stream keys, never for gameplay draws.
/// </summary>
/// <remarks>
/// Relies on wrapping (modulo 2^64) arithmetic, so every operation is <c>unchecked</c>: the result must
/// not depend on <c>CheckForOverflowUnderflow</c>. Changing anything here changes every seed: bump
/// <see cref="SeedFormatVersion.Current"/>.
/// </remarks>
public static class SplitMix64
{
    /// <summary>The 64-bit golden-ratio increment (2^64 / phi), the SplitMix64 "gamma".</summary>
    public const ulong Gamma = 0x9E3779B97F4A7C15UL;

    /// <summary>The SplitMix64 finaliser: a bijective mix of 64 bits.</summary>
    public static ulong Mix(ulong value)
    {
        unchecked
        {
            var z = value;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }
    }

    /// <summary>Advances <paramref name="state"/> and returns the next SplitMix64 output.</summary>
    public static ulong Next(ref ulong state)
    {
        state = unchecked(state + Gamma);
        return Mix(state);
    }
}
