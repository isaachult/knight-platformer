using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Game.Domain.Shared;
using Game.Domain.Shared.Stats;

namespace Game.Domain.Content;

/// <summary>
/// A playable character's starting point: base stats that override the stats' defaults (the player's
/// longer hit window, for example). Content in <c>game/content/players/</c>; see
/// <c>docs/recipes/how-to-add-a-player.md</c>.
/// </summary>
/// <remarks>
/// Base values outside a stat's min and max are allowed: computed values are clamped anyway, and the
/// stat's range lives in another file, which the registry checks only for existence.
/// </remarks>
public sealed record PlayerDefinition : IContentDefinition<PlayerDefinition>
{
    private readonly Dictionary<StatId, float> _baseStatValues;

    private PlayerDefinition(ContentId<PlayerDefinition> id, StatValue[] baseStats)
    {
        Id = id;
        BaseStats = Array.AsReadOnly(baseStats);
        _baseStatValues = baseStats.ToDictionary(s => s.Stat, s => s.Value);
        BaseStatValues = _baseStatValues.AsReadOnly();
    }

    /// <summary>The ID type prefix (<c>player</c>).</summary>
    public static string TypePrefix => "player";

    /// <summary>The player every run uses until there is a choice. Required content.</summary>
    public static ContentId<PlayerDefinition> DefaultId { get; } = ContentId<PlayerDefinition>.Parse("player.default");

    /// <summary>This player's ID.</summary>
    public ContentId<PlayerDefinition> Id { get; }

    /// <inheritdoc />
    public ContentKey Key => Id.Key;

    /// <summary>Base stat values in file order; each stat at most once.</summary>
    public IReadOnlyList<StatValue> BaseStats { get; }

    /// <summary>The same values by stat, ready for a combatant's base values.</summary>
    public IReadOnlyDictionary<StatId, float> BaseStatValues { get; }

    /// <summary>
    /// Validates and creates a definition from what a content file holds, without throwing:
    /// <paramref name="definition"/> is null and <paramref name="problems"/> says what is wrong unless it
    /// returns true.
    /// </summary>
    /// <param name="id">The ID text (<c>player.&lt;name&gt;</c>).</param>
    /// <param name="baseStats">Each base stat's ID text, or null when the file's entry points at no stat, and its value.</param>
    /// <param name="definition">The definition, when valid.</param>
    /// <param name="problems">Every problem found, each a full sentence.</param>
    public static bool TryCreate(
        string? id,
        IReadOnlyList<(string? Stat, float Value)> baseStats,
        [NotNullWhen(true)] out PlayerDefinition? definition,
        out IReadOnlyList<string> problems)
    {
        ArgumentNullException.ThrowIfNull(baseStats);
        var found = new List<string>();
        if (!ContentId<PlayerDefinition>.TryParse(id, out var playerId))
        {
            found.Add(Invariant($"The ID '{id}' must be a player ID (player.<name>, lowercase snake_case)."));
        }

        var values = new List<StatValue>();
        var seen = new HashSet<StatId>();
        for (var i = 0; i < baseStats.Count; i++)
        {
            var (statText, value) = baseStats[i];
            var entry = i + 1;
            if (statText is null)
            {
                found.Add(Invariant($"Base stat {entry} has no stat set."));
                continue;
            }

            if (!StatId.TryParse(statText, out var stat))
            {
                found.Add(Invariant($"Base stat {entry}: '{statText}' is not a stat ID."));
                continue;
            }

            if (!float.IsFinite(value))
            {
                found.Add(Invariant($"Base stat {entry} ({stat}): the value must be finite."));
                continue;
            }

            if (!seen.Add(stat))
            {
                found.Add(Invariant($"Base stat {entry}: {stat} is set more than once."));
                continue;
            }

            values.Add(new StatValue(stat, value));
        }

        problems = found;
        definition = found.Count == 0 ? new PlayerDefinition(playerId, [.. values]) : null;
        return definition is not null;
    }

    /// <inheritdoc />
    /// <remarks>Every stat it sets must exist; the registry rejects the player otherwise.</remarks>
    public void CollectReferences(ICollection<ContentKey> references)
    {
        ArgumentNullException.ThrowIfNull(references);
        foreach (var value in BaseStats)
        {
            references.Add(value.Stat.Key);
        }
    }

    private static string Invariant(FormattableString message) => message.ToString(CultureInfo.InvariantCulture);
}
