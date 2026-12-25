using System.Collections.Generic;
using Game.Definitions.Stats;
using Game.Domain.Combat.Effects;
using Game.Domain.Shared.Stats;
using Godot;

namespace Game.Definitions.Effects;

/// <summary>Grants timed stat modifiers, such as a slow or a haste (<see cref="AddModifiersEffect"/>).</summary>
[GlobalClass]
public partial class AddModifiersEffectResource : EffectResource
{
    [Export]
    public Godot.Collections.Array<ModifierResource> Modifiers { get; set; } = [];

    [Export(PropertyHint.Range, "0.05,60,0.05,suffix:s")]
    public float DurationSeconds { get; set; } = 1f;

    [Export]
    public EffectSubject Subject { get; set; } = EffectSubject.Target;

    /// <inheritdoc />
    public override EffectDefinition ToDefinition()
    {
        var modifiers = new List<Modifier>();
        foreach (var modifier in Modifiers)
        {
            // A null entry becomes a modifier without a stat, which validation reports.
            modifiers.Add(modifier?.ToModifier() ?? new Modifier(default, ModifierOp.Flat, 0f));
        }

        return new AddModifiersEffect(modifiers, DurationSeconds, Subject);
    }
}
