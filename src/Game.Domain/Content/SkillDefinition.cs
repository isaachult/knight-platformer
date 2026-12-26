using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Game.Domain.Combat.Effects;
using Game.Domain.Shared;
using Game.Domain.Shared.Config;

namespace Game.Domain.Content;

/// <summary>
/// A skill (design: skills and spells): a list of effects used at once, then a cooldown. What it does is all in its
/// effects (a projectile is a <see cref="SpawnEffect"/>, a buff an <see cref="AddModifiersEffect"/>). Equipped in
/// skill slots (<see cref="Combat.SkillSlots"/>). Content in <c>game/content/skills/</c>; see
/// <c>docs/recipes/how-to-add-a-skill.md</c>.
/// </summary>
public sealed record SkillDefinition : IContentDefinition<SkillDefinition>, IConfigCheckedContent
{
    private SkillDefinition(ContentId<SkillDefinition> id, float cooldownSeconds, SkillTargeting targeting, EffectList effects, string animation)
    {
        Id = id;
        CooldownSeconds = cooldownSeconds;
        Targeting = targeting;
        Effects = effects;
        Animation = animation;
    }

    /// <summary>The ID type prefix (<c>skill</c>).</summary>
    public static string TypePrefix => "skill";

    /// <summary>This skill's ID.</summary>
    public ContentId<SkillDefinition> Id { get; }

    /// <inheritdoc />
    public ContentKey Key => Id.Key;

    /// <summary>Seconds after a use before it can be used again, before <c>stat.skill_cooldown_factor</c>; positive.</summary>
    public float CooldownSeconds { get; }

    /// <summary>What its effects aim at.</summary>
    public SkillTargeting Targeting { get; }

    /// <summary>What it does, in order; at least one effect.</summary>
    public EffectList Effects { get; }

    /// <summary>
    /// The animation presentation plays on a use (the animation hook): a name in the model's animations, lowercase
    /// snake_case, or empty for none. Nothing plays one yet (placeholder models).
    /// </summary>
    public string Animation { get; }

    /// <summary>Validates and creates a definition without throwing; see <see cref="WeaponDefinition.TryCreate"/>.</summary>
    /// <param name="id">The ID text (<c>skill.&lt;name&gt;</c>).</param>
    /// <param name="cooldownSeconds">See <see cref="CooldownSeconds"/>.</param>
    /// <param name="targeting">See <see cref="Targeting"/>.</param>
    /// <param name="effects">The effects; a null entry is an empty slot in the file.</param>
    /// <param name="animation">See <see cref="Animation"/>; null counts as empty.</param>
    /// <param name="definition">The definition, when valid.</param>
    /// <param name="problems">Every problem found, each a full sentence.</param>
    public static bool TryCreate(
        string? id,
        float cooldownSeconds,
        SkillTargeting targeting,
        IReadOnlyList<EffectDefinition?> effects,
        string? animation,
        [NotNullWhen(true)] out SkillDefinition? definition,
        out IReadOnlyList<string> problems)
    {
        ArgumentNullException.ThrowIfNull(effects);
        var found = new List<string>();
        if (!ContentId<SkillDefinition>.TryParse(id, out var skillId))
        {
            found.Add(Invariant($"The ID '{id}' must be a skill ID (skill.<name>, lowercase snake_case)."));
        }

        if (!(float.IsFinite(cooldownSeconds) && cooldownSeconds > 0f))
        {
            found.Add(Invariant($"The cooldown ({cooldownSeconds}) must be greater than 0."));
        }

        if (!Enum.IsDefined(targeting))
        {
            found.Add(Invariant($"The targeting ({(int)targeting}) must be Self or Aim."));
        }

        if (effects.Count == 0)
        {
            found.Add("A skill needs at least one effect.");
        }

        EffectList.TryCreate(effects, "Skill", out var list, out var effectProblems);
        found.AddRange(effectProblems);
        CheckSubjects(effects, targeting, found);

        animation ??= string.Empty;
        if (animation.Length > 0 && !ContentText.IsSnakeCase(animation))
        {
            found.Add(Invariant($"The animation '{animation}' must be empty or lowercase snake_case."));
        }

        problems = found;
        definition = found.Count == 0 ? new SkillDefinition(skillId, cooldownSeconds, targeting, list!, animation) : null;
        return definition is not null;
    }

    /// <inheritdoc />
    /// <remarks>The content its effects name (modifier stats, what they spawn).</remarks>
    public void CollectReferences(ICollection<ContentKey> references) => Effects.CollectReferences(references);

    /// <inheritdoc />
    public void CheckConfig(GameConfig config, ICollection<string> problems) => Effects.CheckConfig(config, "Skill", problems);

    // Effects that would land on nothing: an aimed skill has no target, and a self skill's target is its user.
    private static void CheckSubjects(IReadOnlyList<EffectDefinition?> effects, SkillTargeting targeting, List<string> problems)
    {
        for (var i = 0; i < effects.Count; i++)
        {
            switch (effects[i])
            {
                case DealDamageEffect when targeting == SkillTargeting.Self:
                    problems.Add(Invariant($"Skill effect {i + 1} deals damage, but a Self skill's target is its user (the team rule blocks it)."));
                    break;
                case SpawnEffect:
                    break;
                case { Subject: EffectSubject.Target } effect when targeting == SkillTargeting.Aim:
                    problems.Add(Invariant($"Skill effect {i + 1} ({effect.GetType().Name}) applies to the target, but an Aim skill has none: set its subject to Self, or spawn a projectile that carries it."));
                    break;
                default:
                    break;
            }
        }
    }

    private static string Invariant(FormattableString message) => message.ToString(CultureInfo.InvariantCulture);
}
