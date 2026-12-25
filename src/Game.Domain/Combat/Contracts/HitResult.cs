namespace Game.Domain.Combat.Contracts;

/// <summary>
/// What a hit did, for feedback in the same physics frame (flash, knockback, death animation). The
/// matching events are published at the next <see cref="Encounter.Tick"/>.
/// </summary>
/// <param name="Outcome">Whether the hit landed, and if not, why.</param>
/// <param name="Damage">Damage dealt after rounding; 0 unless it landed.</param>
/// <param name="Killed">True if this hit took the target to 0 health.</param>
/// <param name="Knockback">Knockback strength after the target's resistance; 0 unless it landed.</param>
public readonly record struct HitResult(HitOutcome Outcome, int Damage, bool Killed, float Knockback)
{
    /// <summary>True if the hit landed.</summary>
    public bool Landed => Outcome == HitOutcome.Landed;

    /// <summary>A hit that was ignored for <paramref name="outcome"/>.</summary>
    public static HitResult Ignored(HitOutcome outcome) => new(outcome, 0, false, 0f);
}
