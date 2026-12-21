namespace Game.Domain.Shared;

/// <summary>
/// An untyped but validated content ID: <c>&lt;type&gt;.&lt;name&gt;</c> in lowercase snake_case
/// (<c>run_effect.fire_on_hit</c>). Each segment starts with a letter, uses only <c>a-z</c>, <c>0-9</c> and
/// <c>_</c>, has no double or trailing underscore and is at most <see cref="MaxSegmentLength"/> characters. Used where a reference can point at any content type
/// (modifier sources, saves, events). <c>default</c> is invalid. Compares ordinally.
/// </summary>
public readonly record struct ContentKey
{
    /// <summary>Longest allowed type or name segment.</summary>
    public const int MaxSegmentLength = 64;

    private ContentKey(string value) => Value = value;

    /// <summary>The ID string, or null for <c>default</c>.</summary>
    public string? Value { get; }

    /// <summary>False for <c>default</c>.</summary>
    public bool IsValid => Value is not null;

    /// <summary>The part before the dot (<c>stat</c> in <c>stat.max_health</c>).</summary>
    public string Type => Value is null ? string.Empty : Value[..Value.IndexOf('.', StringComparison.Ordinal)];

    /// <summary>
    /// The part after the dot (<c>max_health</c> in <c>stat.max_health</c>). Allocates a string: use it
    /// at load time (file name checks, messages), not per frame.
    /// </summary>
    public string Name => Value is null ? string.Empty : Value[(Value.IndexOf('.', StringComparison.Ordinal) + 1)..];

    /// <summary>Parses an ID; never throws.</summary>
    public static bool TryParse(string? text, out ContentKey key)
    {
        if (IsWellFormed(text))
        {
            key = new ContentKey(text!);
            return true;
        }

        key = default;
        return false;
    }

    /// <summary>Parses an ID known to be valid (constants, tests); throws <see cref="FormatException"/> otherwise.</summary>
    public static ContentKey Parse(string text) =>
        TryParse(text, out var key) ? key : throw new FormatException($"'{text}' is not a valid content ID (<type>.<name>, lowercase snake_case).");

    /// <summary>Ordinal comparison; <c>default</c> sorts first.</summary>
    public static int Compare(ContentKey left, ContentKey right) => string.CompareOrdinal(left.Value, right.Value);

    /// <inheritdoc />
    public override string ToString() => Value ?? string.Empty;

    private static bool IsWellFormed(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return false;
        }

        var dot = text.IndexOf('.', StringComparison.Ordinal);
        return dot > 0
            && dot < text.Length - 1
            && text.IndexOf('.', dot + 1) < 0
            && IsSnakeCase(text.AsSpan(0, dot))
            && IsSnakeCase(text.AsSpan(dot + 1));
    }

    /// <summary>True if <paramref name="part"/> is a valid type or name segment (also used for content file names).</summary>
    internal static bool IsValidSegment(ReadOnlySpan<char> part) => IsSnakeCase(part);

    private static bool IsSnakeCase(ReadOnlySpan<char> part)
    {
        if (part.Length == 0 || part.Length > MaxSegmentLength || part[0] is < 'a' or > 'z' || part[^1] == '_')
        {
            return false;
        }

        var previous = '\0';
        foreach (var c in part)
        {
            if (c == '_' && previous == '_')
            {
                return false;
            }

            previous = c;
            if (c is not ((>= 'a' and <= 'z') or (>= '0' and <= '9') or '_'))
            {
                return false;
            }
        }

        return true;
    }
}
