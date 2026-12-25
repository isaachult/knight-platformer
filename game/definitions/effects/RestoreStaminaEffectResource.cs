using Game.Domain.Combat.Effects;
using Godot;

namespace Game.Definitions.Effects;

/// <summary>Restores stamina up to the maximum (<see cref="RestoreStaminaEffect"/>).</summary>
[GlobalClass]
public partial class RestoreStaminaEffectResource : EffectResource
{
    [Export(PropertyHint.Range, "0,1000,0.5")]
    public float Amount { get; set; }

    [Export]
    public EffectSubject Subject { get; set; } = EffectSubject.Self;

    /// <inheritdoc />
    public override EffectDefinition ToDefinition() => new RestoreStaminaEffect(Amount, Subject);
}
