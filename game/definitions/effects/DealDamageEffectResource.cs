using Game.Domain.Combat.Effects;
using Godot;

namespace Game.Definitions.Effects;

/// <summary>Deals damage and knockback to whoever was hit (<see cref="DealDamageEffect"/>).</summary>
[GlobalClass]
public partial class DealDamageEffectResource : EffectResource
{
    [Export(PropertyHint.Range, "0,1000,0.5")]
    public float Damage { get; set; }

    /// <summary>Knockback strength: the push's starting speed (before the target's resistance).</summary>
    [Export(PropertyHint.Range, "0,50,0.1,suffix:m/s")]
    public float Knockback { get; set; }

    /// <inheritdoc />
    public override EffectDefinition ToDefinition() => new DealDamageEffect(Damage, Knockback);
}
