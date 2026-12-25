namespace Game.Domain.Shared.Stats;

/// <summary>A value for one stat, as content sets it (a player's or enemy's base stats).</summary>
/// <param name="Stat">The stat.</param>
/// <param name="Value">Its value; finite.</param>
public readonly record struct StatValue(StatId Stat, float Value);
