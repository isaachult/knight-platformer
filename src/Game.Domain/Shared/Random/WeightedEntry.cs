namespace Game.Domain.Shared.Random;

/// <summary>One candidate for <see cref="Rng.PickWeighted{T}(IReadOnlyList{WeightedEntry{T}})"/>.</summary>
/// <param name="Id">Stable ID (e.g. a content ID); entries must be sorted by it with ordinal comparison.</param>
/// <param name="Weight">Integer weight, zero or more. Zero means never picked.</param>
/// <param name="Value">What the pick returns.</param>
public readonly record struct WeightedEntry<T>(string Id, int Weight, T Value);
