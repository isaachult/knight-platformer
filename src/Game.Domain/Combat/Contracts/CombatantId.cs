using System.Globalization;

namespace Game.Domain.Combat.Contracts;

/// <summary>
/// Identifies one combatant instance for as long as it exists (the player keeps its ID across rooms).
/// Presentation nodes hold it and pass it to the <see cref="Encounter"/>. <c>default</c> (0) is invalid.
/// </summary>
/// <param name="Value">A positive number, unique among live combatants.</param>
public readonly record struct CombatantId(int Value)
{
    /// <summary>False for <c>default</c> and non-positive values.</summary>
    public bool IsValid => Value > 0;

    /// <inheritdoc />
    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"combatant#{Value}");
}
