using System;
using Game.App;
using Game.Domain.Combat.Contracts;
using Godot;

namespace Game.Features.Combat;

/// <summary>
/// Where a combatant can be hit: an <see cref="Area3D"/> on the hurtbox layer that <see cref="Hitbox"/>es
/// detect. Its shape should be tall enough that overlap on the ground plane is what counts. Set
/// <see cref="Combatant"/> when the combatant spawns.
/// </summary>
public partial class Hurtbox : Area3D
{
    /// <summary>The combatant hits on this hurtbox go to; <c>default</c> until set (hits are then ignored).</summary>
    public CombatantId Combatant { get; set; }

    /// <summary>
    /// A hit landed here: what it did, and the push direction on the ground plane (away from the source; may
    /// be zero). Raised in the physics frame the hit resolves, for knockback and feedback.
    /// </summary>
    public event Action<HitResult, Vector2>? HitTaken;

    /// <summary>Called by the <see cref="Hitbox"/> that landed a hit.</summary>
    public void TakeHit(HitResult result, Vector2 direction) => HitTaken?.Invoke(result, direction);

    public override void _Ready()
    {
        CollisionLayer = PhysicsLayers.Hurtboxes;
        CollisionMask = 0;
        Monitoring = false;
        Monitorable = true;
    }
}
