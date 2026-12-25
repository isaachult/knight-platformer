using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Game.Domain.Shared;

namespace Game.Domain.Content;

/// <summary>
/// A weapon: a light-attack combo (one or more steps in order) and a heavy attack. Content in
/// <c>game/content/weapons/</c>; see <c>docs/recipes/how-to-add-a-weapon.md</c>.
/// </summary>
public sealed record WeaponDefinition : IContentDefinition<WeaponDefinition>
{
    private WeaponDefinition(
        ContentId<WeaponDefinition> id,
        AttackDefinition[] comboSteps,
        AttackDefinition heavy,
        float comboWindowSeconds,
        float moveFactorWhileAttacking)
    {
        Id = id;
        ComboSteps = Array.AsReadOnly(comboSteps);
        Heavy = heavy;
        ComboWindowSeconds = comboWindowSeconds;
        MoveFactorWhileAttacking = moveFactorWhileAttacking;
    }

    /// <summary>The ID type prefix (<c>weapon</c>).</summary>
    public static string TypePrefix => "weapon";

    /// <summary>This weapon's ID.</summary>
    public ContentId<WeaponDefinition> Id { get; }

    /// <inheritdoc />
    public ContentKey Key => Id.Key;

    /// <summary>The light-attack combo, in order; at least one step.</summary>
    public IReadOnlyList<AttackDefinition> ComboSteps { get; }

    /// <summary>The heavy attack. It ends the combo.</summary>
    public AttackDefinition Heavy { get; }

    /// <summary>
    /// After an attack's recovery, how long a light press still continues the combo with the next step
    /// instead of starting over.
    /// </summary>
    public float ComboWindowSeconds { get; }

    /// <summary>The share of normal movement speed left while attacking (0 stands still, 1 full speed).</summary>
    public float MoveFactorWhileAttacking { get; }

    /// <summary>
    /// Validates and creates a definition from what a content file holds, without throwing:
    /// <paramref name="definition"/> is null and <paramref name="problems"/> says what is wrong unless it
    /// returns true.
    /// </summary>
    /// <param name="id">The ID text (<c>weapon.&lt;name&gt;</c>).</param>
    /// <param name="comboSteps">The combo steps in order; a null entry is an empty slot in the file.</param>
    /// <param name="heavy">The heavy attack, or null when the file has none.</param>
    /// <param name="comboWindowSeconds">See <see cref="ComboWindowSeconds"/>.</param>
    /// <param name="moveFactorWhileAttacking">See <see cref="MoveFactorWhileAttacking"/>.</param>
    /// <param name="definition">The definition, when valid.</param>
    /// <param name="problems">Every problem found, each a full sentence.</param>
    public static bool TryCreate(
        string? id,
        IReadOnlyList<AttackDefinition?> comboSteps,
        AttackDefinition? heavy,
        float comboWindowSeconds,
        float moveFactorWhileAttacking,
        [NotNullWhen(true)] out WeaponDefinition? definition,
        out IReadOnlyList<string> problems)
    {
        ArgumentNullException.ThrowIfNull(comboSteps);
        var found = new List<string>();
        if (!ContentId<WeaponDefinition>.TryParse(id, out var weaponId))
        {
            found.Add(Invariant($"The ID '{id}' must be a weapon ID (weapon.<name>, lowercase snake_case)."));
        }

        if (comboSteps.Count == 0)
        {
            found.Add("A weapon needs at least one combo step.");
        }

        var steps = new List<AttackDefinition>();
        for (var i = 0; i < comboSteps.Count; i++)
        {
            var step = comboSteps[i];
            if (step is null)
            {
                found.Add(Invariant($"Combo step {i + 1} is empty."));
                continue;
            }

            step.Validate(Invariant($"Combo step {i + 1}"), found);
            steps.Add(step);
        }

        if (heavy is null)
        {
            found.Add("A weapon needs a heavy attack.");
        }
        else
        {
            heavy.Validate("Heavy attack", found);
        }

        if (!(float.IsFinite(comboWindowSeconds) && comboWindowSeconds >= 0f))
        {
            found.Add(Invariant($"The combo window ({comboWindowSeconds}) must be 0 or more seconds."));
        }

        if (!(float.IsFinite(moveFactorWhileAttacking) && moveFactorWhileAttacking is >= 0f and <= 1f))
        {
            found.Add(Invariant($"The move factor while attacking ({moveFactorWhileAttacking}) must be between 0 and 1."));
        }

        problems = found;
        definition = found.Count == 0
            ? new WeaponDefinition(weaponId, [.. steps], heavy!, comboWindowSeconds, moveFactorWhileAttacking)
            : null;
        return definition is not null;
    }

    /// <inheritdoc />
    /// <remarks>A weapon refers to no other content yet (effects come in POC 2).</remarks>
    public void CollectReferences(ICollection<ContentKey> references) => ArgumentNullException.ThrowIfNull(references);

    private static string Invariant(FormattableString message) => message.ToString(CultureInfo.InvariantCulture);
}
