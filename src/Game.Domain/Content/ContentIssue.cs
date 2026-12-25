namespace Game.Domain.Content;

/// <summary>How serious a <see cref="ContentIssue"/> is.</summary>
public enum ContentIssueSeverity
{
    /// <summary>Odd but harmless; the content is kept.</summary>
    Warning,

    /// <summary>The content is dropped or the game can't start.</summary>
    Error,
}

/// <summary>What kind of problem a <see cref="ContentIssue"/> reports.</summary>
public enum ContentIssueKind
{
    /// <summary>A file couldn't be loaded or has the wrong resource type.</summary>
    LoadFailed,

    /// <summary>A resource couldn't be turned into a definition.</summary>
    MappingFailed,

    /// <summary>The file name isn't lowercase snake_case, or the extension isn't a resource one.</summary>
    InvalidFileName,

    /// <summary>The file name differs from the item's ID (warning).</summary>
    FileNameMismatch,

    /// <summary>The item's ID type prefix doesn't belong to its folder.</summary>
    WrongFolder,

    /// <summary>The item has no valid ID.</summary>
    InvalidId,

    /// <summary>Two items share an ID.</summary>
    DuplicateId,

    /// <summary>An item points at an ID that doesn't exist.</summary>
    DanglingReference,

    /// <summary>An item points at an ID whose item was dropped for another problem.</summary>
    DependsOnInvalid,

    /// <summary>A global config value is out of range.</summary>
    InvalidConfig,

    /// <summary>Content the game can't run without is missing.</summary>
    RequiredMissing,

    /// <summary>Two content folders share a name or type prefix.</summary>
    DuplicateFolder,

    /// <summary>A content folder's name or type prefix isn't lowercase snake_case.</summary>
    InvalidFolder,

    /// <summary>A value the game config doesn't allow (a modifier percent outside its range).</summary>
    OutsideConfig,
}

/// <summary>One problem found while loading content. Messages are English developer text.</summary>
/// <param name="Severity">Warning or error.</param>
/// <param name="Kind">What went wrong.</param>
/// <param name="Source">The file path below <c>content/</c>, an ID or a folder name the problem is about.</param>
/// <param name="Message">What is wrong and how to fix it.</param>
public sealed record ContentIssue(ContentIssueSeverity Severity, ContentIssueKind Kind, string Source, string Message);
