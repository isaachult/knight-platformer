using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Game.Domain.Content;
using Game.Domain.Shared;
using Godot;

namespace Game.Definitions.Weapons;

/// <summary>
/// Editor-side form of <see cref="WeaponDefinition"/>: one file per weapon in <c>res://content/weapons/</c>.
/// All validation is in <see cref="WeaponDefinition.TryCreate"/>.
/// </summary>
[GlobalClass]
public partial class WeaponResource : Resource, IContentResource
{
    /// <summary>The weapon's ID (<c>weapon.needle_sword</c>); the file name is the part after the dot.</summary>
    [Export]
    public string Id { get; set; } = string.Empty;

    /// <summary>The light-attack combo, in order.</summary>
    [Export]
    public Godot.Collections.Array<AttackResource?> ComboSteps { get; set; } = [];

    /// <summary>The heavy attack.</summary>
    [Export]
    public AttackResource? Heavy { get; set; }

    /// <summary>After an attack's recovery, how long a light press still continues the combo.</summary>
    [Export(PropertyHint.Range, "0,2,0.01,suffix:s")]
    public float ComboWindowSeconds { get; set; }

    /// <summary>The share of movement speed left while attacking (0 to 1).</summary>
    [Export(PropertyHint.Range, "0,1,0.05")]
    public float MoveFactorWhileAttacking { get; set; }

    /// <inheritdoc />
    public bool TryToDefinition([NotNullWhen(true)] out IContentDefinition? definition, out IReadOnlyList<string> problems)
    {
        var steps = new List<AttackDefinition?>();
        foreach (var step in ComboSteps)
        {
            steps.Add(step?.ToDefinition());
        }

        var ok = WeaponDefinition.TryCreate(Id, steps, Heavy?.ToDefinition(), ComboWindowSeconds, MoveFactorWhileAttacking, out var weapon, out problems);
        definition = weapon;
        return ok;
    }
}
