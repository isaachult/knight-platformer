using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using Game.Domain.Shared;

namespace Game.Domain.Content;

/// <summary>
/// All valid content, looked up by ID or listed by type. Immutable once built by
/// <see cref="ContentRegistryBuilder"/>. Listings are always in ordinal ID order, never in
/// dictionary or load order, so seeded picks over them are the same on every machine.
/// </summary>
public sealed class ContentRegistry
{
    private readonly Dictionary<ContentKey, IContentDefinition> _definitions;
    private readonly ContentKey[] _keys;
    private readonly ConcurrentDictionary<Type, object> _byType = new();

    internal ContentRegistry(Dictionary<ContentKey, IContentDefinition> definitions)
    {
        _definitions = definitions;
        _keys = [.. definitions.Keys];
        Array.Sort(_keys, ContentKey.Compare);
    }

    /// <summary>A registry with no content.</summary>
    public static ContentRegistry Empty { get; } = new([]);

    /// <summary>Number of items.</summary>
    public int Count => _keys.Length;

    /// <summary>Every ID, in ordinal order.</summary>
    public IReadOnlyList<ContentKey> Keys => _keys;

    /// <summary>True if an item with this ID exists (any type).</summary>
    public bool Contains(ContentKey key) => key.IsValid && _definitions.ContainsKey(key);

    /// <summary>Looks an item up; false for <c>default</c>, unknown IDs, or an item of another type.</summary>
    public bool TryGet<T>(ContentId<T> id, [NotNullWhen(true)] out T? definition)
        where T : class, IContentDefinition<T>
    {
        if (id.IsValid && _definitions.TryGetValue(id.Key, out var found) && found is T typed)
        {
            definition = typed;
            return true;
        }

        definition = null;
        return false;
    }

    /// <summary>
    /// Looks an item up and throws <see cref="KeyNotFoundException"/> if it is missing. For content
    /// the game requires; use <see cref="TryGet{T}"/> for IDs that come from saves or other data.
    /// </summary>
    public T Get<T>(ContentId<T> id)
        where T : class, IContentDefinition<T> =>
        TryGet(id, out var definition)
            ? definition
            : throw new KeyNotFoundException($"No {T.TypePrefix} content with ID '{id}'.");

    /// <summary>
    /// All items of one type in ordinal ID order. The list is built on the first call per type and
    /// reused: call it once at load time, not for the first time in a per-frame path.
    /// </summary>
    public IReadOnlyList<T> All<T>()
        where T : class, IContentDefinition<T>
    {
        if (_byType.TryGetValue(typeof(T), out var cached))
        {
            return (T[])cached;
        }

        var items = new List<T>();
        foreach (var key in _keys)
        {
            if (_definitions[key] is T typed)
            {
                items.Add(typed);
            }
        }

        var array = items.ToArray();
        _byType[typeof(T)] = array;
        return array;
    }
}
