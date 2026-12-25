using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Game.Domain.Shared;
using Game.Domain.Shared.Stats;

namespace Game.Domain.Content;

/// <summary>
/// An enemy kind: base stats, body size, one attack and how it behaves. Content in
/// <c>game/content/enemies/</c>; see <c>docs/recipes/how-to-add-an-enemy.md</c>.
/// </summary>
public sealed record EnemyDefinition : IContentDefinition<EnemyDefinition>
{
    private EnemyDefinition(
        ContentId<EnemyDefinition> id,
        StatValue[] baseStats,
        float size,
        AttackDefinition attack,
        float noticeRange,
        float attackRange,
        EnemyBehaviour behaviour,
        string[] tags)
    {
        Id = id;
        Behaviour = behaviour;
        _tags = tags;
        Tags = Array.AsReadOnly(tags);
        BaseStats = Array.AsReadOnly(baseStats);
        BaseStatValues = baseStats.ToDictionary(s => s.Stat, s => s.Value).AsReadOnly();
        Size = size;
        Attack = attack;
        NoticeRange = noticeRange;
        AttackRange = attackRange;
    }

    /// <summary>The ID type prefix (<c>enemy</c>).</summary>
    public static string TypePrefix => "enemy";

    /// <summary>This enemy's ID.</summary>
    public ContentId<EnemyDefinition> Id { get; }

    /// <inheritdoc />
    public ContentKey Key => Id.Key;

    /// <summary>Stat values that override the stats' defaults, in file order.</summary>
    public IReadOnlyList<StatValue> BaseStats { get; }

    /// <summary>The same values, by stat.</summary>
    public IReadOnlyDictionary<StatId, float> BaseStatValues { get; }

    /// <summary>Body size as a multiple of the standard (player-sized) body; scales its shapes and model.</summary>
    public float Size { get; }

    /// <summary>Its attack. Reach is measured from the body's centre, so a big enemy needs a longer reach.</summary>
    public AttackDefinition Attack { get; }

    /// <summary>How close (metres, centre to centre) the target must come before the enemy notices it.</summary>
    public float NoticeRange { get; }

    /// <summary>How close (metres, centre to centre) the enemy gets before it starts its attack.</summary>
    public float AttackRange { get; }

    /// <summary>How it fights, with that behaviour's numbers.</summary>
    public EnemyBehaviour Behaviour { get; }

    /// <summary>
    /// Content tags (lowercase snake_case, unique), such as <c>cat</c>. Code asks <see cref="HasTag"/> with a tag that
    /// comes from data (the lure's settings), never a setting word written in code.
    /// </summary>
    public IReadOnlyList<string> Tags { get; }

    private readonly string[] _tags;

    /// <summary>Whether it carries <paramref name="tag"/> (ordinal comparison).</summary>
    public bool HasTag(string tag)
    {
        // A for loop over the array: called per frame by the lure, so no enumerator allocation.
        for (var i = 0; i < _tags.Length; i++)
        {
            if (string.Equals(_tags[i], tag, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Validates and creates a definition from what a content file holds, without throwing:
    /// <paramref name="definition"/> is null and <paramref name="problems"/> says what is wrong unless it
    /// returns true.
    /// </summary>
    public static bool TryCreate(
        string? id,
        IReadOnlyList<(string? Stat, float Value)> baseStats,
        float size,
        AttackDefinition? attack,
        float noticeRange,
        float attackRange,
        [NotNullWhen(true)] out EnemyDefinition? definition,
        out IReadOnlyList<string> problems,
        EnemyBehaviour? behaviour = null,
        IReadOnlyList<string?>? tags = null)
    {
        ArgumentNullException.ThrowIfNull(baseStats);
        var found = new List<string>();
        if (!ContentId<EnemyDefinition>.TryParse(id, out var enemyId))
        {
            found.Add(Invariant($"The ID '{id}' must be an enemy ID (enemy.<name>, lowercase snake_case)."));
        }

        var values = BaseStatList.Parse(baseStats, found);
        RequirePositive(size, "size", found);
        RequirePositive(noticeRange, "notice range", found);
        RequirePositive(attackRange, "attack range", found);
        if (attack is null)
        {
            found.Add("An enemy needs an attack.");
        }
        else
        {
            attack.Validate("Attack", found);
        }

        behaviour ??= EnemyBehaviour.Melee;
        behaviour.Validate(attackRange, attack, found);
        var tagList = ParseTags(tags, found);

        problems = found;
        definition = found.Count == 0
            ? new EnemyDefinition(enemyId, values, size, attack!, noticeRange, attackRange, behaviour, tagList)
            : null;
        return definition is not null;
    }

    /// <inheritdoc />
    public void CollectReferences(ICollection<ContentKey> references)
    {
        ArgumentNullException.ThrowIfNull(references);
        foreach (var value in BaseStats)
        {
            references.Add(value.Stat.Key);
        }

        if (Behaviour.Projectile.IsValid)
        {
            references.Add(Behaviour.Projectile);
        }
    }

    private static string[] ParseTags(IReadOnlyList<string?>? tags, List<string> problems)
    {
        if (tags is null || tags.Count == 0)
        {
            return [];
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var tag in tags)
        {
            if (!IsSnakeCase(tag))
            {
                problems.Add(Invariant($"The tag '{tag}' must be lowercase snake_case."));
            }
            else if (!seen.Add(tag!))
            {
                problems.Add(Invariant($"The tag '{tag}' is listed twice."));
            }
        }

        var result = new string[seen.Count];
        seen.CopyTo(result);
        Array.Sort(result, StringComparer.Ordinal);
        return result;
    }

    private static bool IsSnakeCase(string? text)
    {
        if (string.IsNullOrEmpty(text) || text[0] is < 'a' or > 'z' || text[^1] == '_')
        {
            return false;
        }

        foreach (var c in text)
        {
            if (c is not ((>= 'a' and <= 'z') or (>= '0' and <= '9') or '_'))
            {
                return false;
            }
        }

        return true;
    }

    private static void RequirePositive(float value, string what, List<string> problems)
    {
        if (!(float.IsFinite(value) && value > 0f))
        {
            problems.Add(Invariant($"The {what} ({value}) must be greater than 0."));
        }
    }

    private static string Invariant(FormattableString message) => message.ToString(CultureInfo.InvariantCulture);
}
