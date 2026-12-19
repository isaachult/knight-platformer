namespace Game.Domain.Shared.Random;

/// <summary>
/// Version of everything that turns a <see cref="RunSeed"/> into results: the generator
/// (<see cref="Pcg32"/>), the derivation (<see cref="Rng.For(RunSeed, string)"/>, <see cref="SplitMix64"/>,
/// <see cref="StableHash"/>) and the stream keys (<see cref="RngStreams"/>). Stored in saves and shared
/// seeds. Bump it, with a decision record, whenever any of those change (decision 0008).
/// </summary>
public static class SeedFormatVersion
{
    public const int Current = 1;
}
