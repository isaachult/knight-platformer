namespace Game.Domain.Content;

/// <summary>Where a piece of content came from: a file in a content folder.</summary>
/// <param name="Folder">The folder name below <c>content/</c>.</param>
/// <param name="FileName">The file name including its extension.</param>
public readonly record struct ContentSource(string Folder, string FileName)
{
    /// <summary>The path below <c>content/</c>, for messages: <c>weapons/needle_sword.tres</c>.</summary>
    public string Path => Folder + "/" + FileName;
}
