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

    /// <summary>Ignored: the hit comes from the target's own team and friendly fire is off, or the target hit itself.</summary>
    SameTeam = 3,

    /// <summary>Ignored: the target is already dead.</summary>
    TargetDead = 4,

    /// <summary>Ignored: the target isn't in this encounter (e.g. removed this frame).</summary>
    NotInEncounter = 5,
}
