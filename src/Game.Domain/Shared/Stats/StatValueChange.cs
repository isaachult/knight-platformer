namespace Game.Domain.Shared.Stats;

/// <summary>A computed stat value that changed because of a grant being added, removed or expiring.</summary>
public readonly record struct StatValueChange(StatId Stat, float OldValue, float NewValue);
