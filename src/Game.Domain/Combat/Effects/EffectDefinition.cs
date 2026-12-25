using System.Globalization;
using Game.Domain.Shared;
using Game.Domain.Shared.Stats;

namespace Game.Domain.Combat.Effects;

/// <summary>Who an effect applies to: the target of the hit or skill, or the one using it.</summary>
public enum EffectSubject
{
    /// <summary>The target (whoever was hit). Effects with a point but no target (a spawn) ignore this.</summary>
    Target = 0,

    /// <summary>The source itself (a skill that heals or speeds up its user).</summary>
    Self = 1,
}

/// <summary>
/// One small rule with data (decision 0005): what a weapon hit, projectile, skill or item does. Definitions are
/// immutable; <see cref="Encounter.ApplyEffects"/> runs them. Content holds them inside other definitions
/// (a projectile's on-hit effects, a skill's effects), which validate them with <see cref="Validate"/>.
/// </summary>
/// <param name="Subject">Who it applies to.</param>
public abstract record EffectDefinition(EffectSubject Subject)
{
    /// <summary>Checks a list of effects; adds one line per problem, prefixed with <paramref name="name"/>.</summary>
    internal static void Validate(IReadOnlyList<EffectDefinition?> effects, string name, List<string> problems)
    {
        ArgumentNullException.ThrowIfNull(effects);
        ArgumentNullException.ThrowIfNull(problems);
        for (var i = 0; i < effects.Count; i++)
        {
            var where = string.Create(CultureInfo.InvariantCulture, $"{name} effect {i + 1}");
            var effect = effects[i];
            if (effect is null)
            {
                problems.Add($"{where} is empty.");
                continue;
            }

            if (!Enum.IsDefined(effect.Subject))
            {
                problems.Add($"{where} has an unknown subject.");
            }

            effect.ValidateFields(where, problems);
        }
    }

    /// <summary>Adds a line per invalid field.</summary>
    private protected abstract void ValidateFields(string where, List<string> problems);

    private protected static void RequireNonNegative(float value, string where, string field, List<string> problems)
    {
        if (!float.IsFinite(value) || value < 0)
        {
            problems.Add($"{where}: {field} must be finite and not negative.");
        }
    }
}

/// <summary>Deals damage and knockback to the target, through <see cref="Encounter.ResolveHit"/> (teams, invulnerability, death).</summary>
/// <param name="Damage">Damage before rounding.</param>
/// <param name="Knockback">Knockback strength before the target's resistance.</param>
public sealed record DealDamageEffect(float Damage, float Knockback = 0f) : EffectDefinition(EffectSubject.Target)
{
    private protected override void ValidateFields(string where, List<string> problems)
    {
        RequireNonNegative(Damage, where, "damage", problems);
        RequireNonNegative(Knockback, where, "knockback", problems);
    }
}

/// <summary>Restores health, up to the maximum. The dead aren't healed.</summary>
/// <param name="Amount">Health before rounding.</param>
/// <param name="Subject">Who is healed.</param>
public sealed record HealEffect(float Amount, EffectSubject Subject = EffectSubject.Self) : EffectDefinition(Subject)
{
    private protected override void ValidateFields(string where, List<string> problems) =>
        RequireNonNegative(Amount, where, "amount", problems);
}

/// <summary>Restores stamina, up to the maximum. The dead get none.</summary>
/// <param name="Amount">Stamina.</param>
/// <param name="Subject">Who gets it.</param>
public sealed record RestoreStaminaEffect(float Amount, EffectSubject Subject = EffectSubject.Self) : EffectDefinition(Subject)
{
    private protected override void ValidateFields(string where, List<string> problems) =>
        RequireNonNegative(Amount, where, "amount", problems);
}

/// <summary>
/// Grants timed stat modifiers (a slow, a haste) through the stat pipeline: a <see cref="SourceKind.Timed"/>
/// grant from the effect's source content, which expires on its own. Each use is its own grant.
/// </summary>
/// <param name="Modifiers">The modifiers; at least one.</param>
/// <param name="DurationSeconds">How long they last; positive.</param>
/// <param name="Subject">Who gets them.</param>
public sealed record AddModifiersEffect(IReadOnlyList<Modifier> Modifiers, float DurationSeconds, EffectSubject Subject = EffectSubject.Target)
    : EffectDefinition(Subject)
{
    /// <summary>The modifiers, copied: changing the list passed in changes nothing here.</summary>
    public IReadOnlyList<Modifier> Modifiers { get; } = Modifiers is null ? null! : Array.AsReadOnly(Modifiers.ToArray());

    /// <summary>Equal when the same modifiers (in order), duration and subject.</summary>
    public bool Equals(AddModifiersEffect? other) =>
        other is not null
        && base.Equals(other)
        && DurationSeconds.Equals(other.DurationSeconds)
        && (ReferenceEquals(Modifiers, other.Modifiers) || (Modifiers is not null && other.Modifiers is not null && Modifiers.SequenceEqual(other.Modifiers)));

    /// <inheritdoc />
    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(base.GetHashCode());
        hash.Add(DurationSeconds);
        if (Modifiers is not null)
        {
            foreach (var modifier in Modifiers)
            {
                hash.Add(modifier);
            }
        }

        return hash.ToHashCode();
    }

    private protected override void ValidateFields(string where, List<string> problems)
    {
        if (Modifiers is null || Modifiers.Count == 0)
        {
            problems.Add($"{where}: needs at least one modifier.");
        }
        else
        {
            foreach (var modifier in Modifiers)
            {
                if (modifier is null || !modifier.Stat.IsValid || !Enum.IsDefined(modifier.Op) || !float.IsFinite(modifier.Value))
                {
                    problems.Add($"{where}: a modifier needs a stat, a known operation and a finite value.");
                }
            }
        }

        if (!float.IsFinite(DurationSeconds) || DurationSeconds <= 0)
        {
            problems.Add($"{where}: duration must be finite and positive.");
        }
    }
}

/// <summary>
/// Asks presentation to spawn something (a projectile, an area) at the effect's point, going the effect's
/// direction: records <see cref="Contracts.SpawnRequested"/>. The domain never creates nodes (decision 0005).
/// </summary>
/// <param name="What">The content to spawn (a projectile's ID).</param>
public sealed record SpawnEffect(ContentKey What) : EffectDefinition(EffectSubject.Target)
{
    private protected override void ValidateFields(string where, List<string> problems)
    {
        if (!What.IsValid)
        {
            problems.Add($"{where}: needs a well-formed ID of what to spawn (<type>.<name>, lowercase).");
        }
    }
}
