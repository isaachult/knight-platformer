namespace Game.Domain.Combat.Contracts;

/// <summary>What <see cref="Encounter.ResolveHit"/> did with a hit.</summary>
public enum HitOutcome
{
    /// <summary>Not a result; <c>default</c>.</summary>
    None = 0,

    /// <summary>The hit landed: damage and knockback applied (damage may round to 0).</summary>
    Landed = 1,

    /// <summary>Ignored: the target is invulnerable (after a hit, or dodging).</summary>
    Invulnerable = 2,

    /// <summary>Ignored: attacker and target are on one team and friendly fire is off, or they are the same combatant.</summary>
    SameTeam = 3,

    /// <summary>Ignored: the target is already dead.</summary>
    TargetDead = 4,

    /// <summary>Ignored: the attacker or the target isn't in this encounter (e.g. removed this frame).</summary>
    NotInEncounter = 5,
}
