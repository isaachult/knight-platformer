namespace Game.Domain.Shared;

/// <summary>
/// A piece of loaded content (a weapon, an enemy, a stat definition): an immutable domain record with
/// a stable ID. The Godot side maps each <c>.tres</c> to one of these; the registry holds them.
/// </summary>
public interface IContentDefinition
{
    /// <summary>The definition's stable ID (<c>weapon.needle_sword</c>).</summary>
    ContentKey Key { get; }

    /// <summary>
    /// Adds every content ID this definition points at (a weapon's skill, an enemy's drops) to
    /// <paramref name="references"/>. Content validation uses it to find dangling references.
    /// </summary>
    void CollectReferences(ICollection<ContentKey> references);
}

/// <summary>
/// A content definition that knows its ID type prefix. A separate interface because a static
/// abstract member would stop <see cref="IContentDefinition"/> from being used as a plain type (CS8920).
/// </summary>
/// <typeparam name="TSelf">The implementing record itself.</typeparam>
public interface IContentDefinition<TSelf> : IContentDefinition
    where TSelf : class, IContentDefinition<TSelf>
{
    /// <summary>The ID type prefix of this kind of content (<c>weapon</c> in <c>weapon.needle_sword</c>).</summary>
    static abstract string TypePrefix { get; }
}
