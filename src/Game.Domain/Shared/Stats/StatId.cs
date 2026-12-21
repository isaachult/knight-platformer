namespace Game.Domain.Shared.Stats;

/// <summary>
/// Identifies a stat (<c>stat.max_health</c>): a <see cref="ContentKey"/> with the <c>stat</c> type.
/// The list of stats is content; code-read stats have constants in <see cref="CoreStats"/>.
/// </summary>
// TODO(#134): becomes ContentId<StatDefinition> once typed content IDs exist.
public readonly record struct StatId
{
    /// <summary>The required ID type.</summary>
    public const string TypePrefix = "stat";

    private StatId(ContentKey key) => Key = key;

    /// <summary>The underlying content key; invalid for <c>default</c>.</summary>
    public ContentKey Key { get; }

    /// <summary>False for <c>default</c>.</summary>
    public bool IsValid => Key.IsValid;

    /// <summary>Parses a stat ID; never throws.</summary>
    public static bool TryParse(string? text, out StatId id)
    {
        if (ContentKey.TryParse(text, out var key) && key.Type == TypePrefix)
        {
            id = new StatId(key);
            return true;
        }

        id = default;
        return false;
    }

    /// <summary>Parses a stat ID known to be valid; throws <see cref="FormatException"/> otherwise.</summary>
    public static StatId Parse(string text) =>
        TryParse(text, out var id) ? id : throw new FormatException($"'{text}' is not a valid stat ID (stat.<name>).");

    /// <summary>Ordinal comparison by ID.</summary>
    public static int Compare(StatId left, StatId right) => ContentKey.Compare(left.Key, right.Key);

    /// <inheritdoc />
    public override string ToString() => Key.ToString();
}
