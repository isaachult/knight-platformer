namespace Game.Domain.Shared.Random;

/// <summary>
/// Stream keys from decision 0008. A new kind of roll gets a new key here instead of drawing from an
/// existing stream. Renaming or removing a key changes seeds: bump <see cref="SeedFormatVersion.Current"/>.
/// </summary>
/// <remarks>
/// A run crosses several maps and node IDs are only unique within a map, so <b>per-node streams use the
/// pair (mapIndex, nodeId)</b>: <c>Rng.For(runSeed, key, mapIndex, nodeId)</c>, where mapIndex is the map's
/// position in the run (0 for the first). Each key is always used with the same number of discriminators.
/// </remarks>
public static class RngStreams
{
    /// <summary>Map generation, one stream per map: <c>Rng.For(runSeed, Map, mapIndex)</c>.</summary>
    public const string Map = "map";

    /// <summary>The exact reward rolled on arrival: <c>Rng.For(runSeed, Reward, mapIndex, nodeId)</c>.</summary>
    public const string Reward = "reward";

    /// <summary>Which run effects are offered at a node: <c>Rng.For(runSeed, EffectPool, mapIndex, nodeId)</c>.</summary>
    public const string EffectPool = "effect_pool";

    /// <summary>
    /// Probabilistic rounding of fractional reward amounts (<see cref="Rng.RoundProbabilistically(int)"/>):
    /// <c>Rng.For(runSeed, RewardRounding, mapIndex, nodeId)</c>. Never the <see cref="Reward"/> stream, so a
    /// rounding roll can't shift which reward is picked.
    /// </summary>
    public const string RewardRounding = "reward_rounding";

    /// <summary>Combat rolls (crits, proc chances): <c>Rng.For(runSeed, Combat)</c>. Seeded, but runs aren't expected to replay.</summary>
    public const string Combat = "combat";
}
