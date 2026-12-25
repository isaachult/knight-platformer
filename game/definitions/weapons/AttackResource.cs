using Game.Domain.Content;
using Godot;

namespace Game.Definitions.Weapons;

/// <summary>
/// Editor-side form of <see cref="AttackDefinition"/>: one attack inside a <see cref="WeaponResource"/>.
/// Properties are left at C# defaults; the .tres decides. Validation is in <see cref="WeaponDefinition.TryCreate"/>.
/// </summary>
[GlobalClass]
public partial class AttackResource : Resource
{
    [Export(PropertyHint.Range, "0,1000,0.5")]
    public float Damage { get; set; }

    /// <summary>Knockback strength: the push's starting speed (before the target's resistance).</summary>
    [Export(PropertyHint.Range, "0,50,0.1,suffix:m/s")]
    public float Knockback { get; set; }

    [Export(PropertyHint.Range, "0,200,1")]
    public float StaminaCost { get; set; }

    [Export(PropertyHint.Range, "0,2,0.01,suffix:s")]
    public float WindupSeconds { get; set; }

    [Export(PropertyHint.Range, "0.01,2,0.01,suffix:s")]
    public float ActiveSeconds { get; set; }

    [Export(PropertyHint.Range, "0,2,0.01,suffix:s")]
    public float RecoverySeconds { get; set; }

    [Export(PropertyHint.Range, "0.1,10,0.05,suffix:m")]
    public float Reach { get; set; }

    [Export(PropertyHint.Range, "0.1,10,0.05,suffix:m")]
    public float Width { get; set; }

    /// <summary>The domain form.</summary>
    public AttackDefinition ToDefinition() =>
        new(Damage, Knockback, StaminaCost, WindupSeconds, ActiveSeconds, RecoverySeconds, Reach, Width);
}
