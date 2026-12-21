namespace Game.Domain.Content;

/// <summary>
/// One folder of content files, <c>content/&lt;Name&gt;/</c>, whose items all have IDs with the type
/// prefix <paramref name="TypePrefix"/> (for example folder <c>weapons</c>, prefix <c>weapon</c>).
/// </summary>
/// <param name="Name">The folder name below <c>content/</c> (lowercase snake_case).</param>
/// <param name="TypePrefix">The ID type prefix every item in the folder must have.</param>
public sealed record ContentFolder(string Name, string TypePrefix);
