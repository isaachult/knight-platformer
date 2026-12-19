namespace Game.Domain.Shared.Random;

/// <summary>
/// Stream keys from decision 0008. A new kind of roll gets a new key here instead of drawing from an
/// existing stream. Renaming or removing a key changes seeds: bump <see cref="SeedFormatVersion.Current"/>.
/// </summary>
public static class RngStreams
{
    /// <summary>Map generation: <c>Rng.For(runSeed, Map)</c>.</summary>
    public const string Map = "map";

    /// <summary>The exact reward rolled on arrival: <c>Rng.For(runSeed, Reward, nodeId)</c>.</summary>
    public const string Reward = "reward";

    /// <summary>Which run effects are offered at a node: <c>Rng.For(runSeed, EffectPool, nodeId)</c>.</summary>
    public const string EffectPool = "effect_pool";

    /// <summary>Rounding of fractional reward amounts: <c>Rng.For(runSeed, RewardRounding, nodeId)</c>.</summary>
    public const string RewardRounding = "reward_rounding";

    /// <summary>Combat rolls (crits, proc chances): <c>Rng.For(runSeed, Combat)</c>. Seeded, but runs aren't expected to replay.</summary>
    public const string Combat = "combat";
}
