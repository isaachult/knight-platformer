namespace Game.Domain.Content;

/// <summary>
/// One attack of a weapon (a combo step or the heavy attack): what it deals, its timing, and the shape of its
/// hitbox on the ground plane, a box in front of the attacker.
/// </summary>
/// <param name="Damage">Damage per hit.</param>
/// <param name="Knockback">Knockback strength per hit.</param>
/// <param name="StaminaCost">Stamina spent when the attack starts; the attack doesn't start without it.</param>
/// <param name="WindupSeconds">Time from the press until the hitbox is out.</param>
/// <param name="ActiveSeconds">Time the hitbox is out.</param>
/// <param name="RecoverySeconds">Time after the hitbox until the attacker can act again.</param>
/// <param name="Reach">How far the hitbox reaches in front, in metres.</param>
/// <param name="Width">How wide the hitbox is, in metres.</param>
public sealed record AttackDefinition(
    float Damage,
    float Knockback,
    float StaminaCost,
    float WindupSeconds,
    float ActiveSeconds,
    float RecoverySeconds,
    float Reach,
    float Width)
{
    /// <summary>The whole attack, from press to the end of recovery.</summary>
    public float TotalSeconds => WindupSeconds + ActiveSeconds + RecoverySeconds;

    /// <summary>Adds a sentence to <paramref name="problems"/> for every unusable value; <paramref name="name"/> names the attack.</summary>
    internal void Validate(string name, ICollection<string> problems)
    {
        RequireAtLeast(Damage, 0f, name, "damage", problems);
        RequireAtLeast(Knockback, 0f, name, "knockback", problems);
        RequireAtLeast(StaminaCost, 0f, name, "stamina cost", problems);
        RequireAtLeast(WindupSeconds, 0f, name, "wind-up", problems);
        RequireAbove(ActiveSeconds, name, "active time", problems);
        RequireAtLeast(RecoverySeconds, 0f, name, "recovery", problems);
        RequireAbove(Reach, name, "reach", problems);
        RequireAbove(Width, name, "width", problems);
    }

    private static void RequireAtLeast(float value, float min, string name, string what, ICollection<string> problems)
    {
        if (!(float.IsFinite(value) && value >= min))
        {
            problems.Add(Invariant($"{name}: the {what} ({value}) must be {min} or more."));
        }
    }

    private static void RequireAbove(float value, string name, string what, ICollection<string> problems)
    {
        if (!(float.IsFinite(value) && value > 0f))
        {
            problems.Add(Invariant($"{name}: the {what} ({value}) must be greater than 0."));
        }
    }

    private static string Invariant(FormattableString message) => message.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
