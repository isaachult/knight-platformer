namespace Game.Domain.Shared.Stats;

/// <summary>
/// A change to one stat, as content defines it. The <see cref="ModifierSource"/> is attached when
/// it is granted to a <see cref="StatSheet"/> (see <see cref="AppliedModifier"/>).
/// </summary>
public sealed record Modifier(StatId Stat, ModifierOp Op, float Value);
