namespace Game.Domain.Shared.Stats;

/// <summary>A modifier as granted to a sheet: the change plus the unique grant it came from.</summary>
public sealed record AppliedModifier(Modifier Modifier, ModifierSource Source);
