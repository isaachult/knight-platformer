using System.Globalization;

namespace Game.Domain.Shared;

/// <summary>
/// A content ID of one type: a <see cref="ContentKey"/> whose type prefix is the one
/// <typeparamref name="T"/> declares. Use it wherever a field points at one kind of content, so
/// "a weapon where a skill belongs" doesn't compile. <c>default</c> is invalid. Compares ordinally.
/// </summary>
/// <typeparam name="T">The kind of content this ID names.</typeparam>
public readonly record struct ContentId<T>
    where T : class, IContentDefinition<T>
{
    private ContentId(ContentKey key) => Key = key;

    /// <summary>The underlying key; invalid for <c>default</c>.</summary>
    public ContentKey Key { get; }

    /// <summary>False for <c>default</c>.</summary>
    public bool IsValid => Key.IsValid;

    /// <summary>Parses an ID of this type; never throws.</summary>
    public static bool TryParse(string? text, out ContentId<T> id) =>
        ContentKey.TryParse(text, out var key) ? TryFrom(key, out id) : Fail(out id);

    /// <summary>Wraps a key if its type prefix is this type's.</summary>
    public static bool TryFrom(ContentKey key, out ContentId<T> id)
    {
        if (key.IsValid && string.Equals(key.Type, T.TypePrefix, StringComparison.Ordinal))
        {
            id = new ContentId<T>(key);
            return true;
        }

        return Fail(out id);
    }

    /// <summary>Parses an ID known to be valid (constants, tests); throws <see cref="FormatException"/> otherwise.</summary>
    public static ContentId<T> Parse(string text) =>
        TryParse(text, out var id)
            ? id
            : throw new FormatException(string.Create(CultureInfo.InvariantCulture, $"'{text}' is not a valid '{T.TypePrefix}' content ID."));

    /// <summary>Ordinal comparison; <c>default</c> sorts first.</summary>
    public static int Compare(ContentId<T> left, ContentId<T> right) => ContentKey.Compare(left.Key, right.Key);

    /// <inheritdoc />
    public override string ToString() => Key.ToString();

    private static bool Fail(out ContentId<T> id)
    {
        id = default;
        return false;
    }
}
