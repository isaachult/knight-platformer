namespace Game.Domain.Content;

/// <summary>The outcome of loading content: the content, if the game can run on it, and every issue found.</summary>
/// <param name="Content">Null when required content (the config included) is missing or invalid.</param>
/// <param name="Issues">Sorted by source, kind, then message, so the list is the same for the same files.</param>
public sealed record ContentLoadResult(LoadedContent? Content, IReadOnlyList<ContentIssue> Issues)
{
    /// <summary>Number of error issues.</summary>
    public int ErrorCount => Issues.Count(issue => issue.Severity == ContentIssueSeverity.Error);

    /// <summary>Number of warning issues.</summary>
    public int WarningCount => Issues.Count(issue => issue.Severity == ContentIssueSeverity.Warning);

    /// <summary>True if any issue is an error (some content was dropped, or the game can't start).</summary>
    public bool HasErrors => ErrorCount > 0;
}
