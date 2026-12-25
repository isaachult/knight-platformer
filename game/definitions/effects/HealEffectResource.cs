using Game.Domain.Combat.Effects;
using Godot;

namespace Game.Definitions.Effects;

/// <summary>Restores health up to the maximum (<see cref="HealEffect"/>).</summary>
[GlobalClass]
public partial class HealEffectResource : EffectResource
{
    [Export(PropertyHint.Range, "0,1000,0.5")]
    public float Amount { get; set; }

    [Export]
    public EffectSubject Subject { get; set; } = EffectSubject.Self;

    /// <inheritdoc />
    public override EffectDefinition ToDefinition() => new HealEffect(Amount, Subject);
}
