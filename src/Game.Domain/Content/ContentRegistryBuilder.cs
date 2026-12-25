using System.Globalization;
using Game.Domain.Shared;
using Game.Domain.Shared.Config;

namespace Game.Domain.Content;

/// <summary>
/// Collects what the Godot side loaded (definitions, load failures, the config) and validates it into
/// a <see cref="ContentLoadResult"/>. The result doesn't depend on the order of the calls: entries are
/// sorted before any check, so issues and the registry are the same for the same files.
/// </summary>
public sealed class ContentRegistryBuilder
{
    /// <summary>Where the global config lives, for messages.</summary>
    public const string ConfigPath = "config/game_config.tres";

    private readonly List<ContentFolder> _folders = [];
    private readonly List<Entry> _entries = [];
    private readonly List<ContentIssue> _failures = [];
    private readonly List<ContentKey> _required = [];
    private string _configSource = ConfigPath;
    private bool _configSet;
    private GameConfig? _config;
    private IReadOnlyList<ConfigError> _configErrors = [];

    /// <summary>Registers a content folder. Items are checked against its type prefix.</summary>
    public void AddFolder(ContentFolder folder)
    {
        ArgumentNullException.ThrowIfNull(folder);
        _folders.Add(folder);
    }

    /// <summary>Adds a loaded definition from <paramref name="fileName"/> in <paramref name="folder"/>.</summary>
    public void Add(ContentFolder folder, string fileName, IContentDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(folder);
        ArgumentNullException.ThrowIfNull(fileName);
        ArgumentNullException.ThrowIfNull(definition);
        _entries.Add(new Entry(folder, fileName, definition));
    }

    /// <summary>Records a file that couldn't be loaded or mapped. Always an error.</summary>
    public void AddFailure(ContentSource source, ContentIssueKind kind, string message) =>
        _failures.Add(new ContentIssue(ContentIssueSeverity.Error, kind, source.Path, message));

    /// <summary>Records the result of mapping the global config: a config, or the errors that stopped it.</summary>
    public void SetConfig(ContentSource source, GameConfig? config, IReadOnlyList<ConfigError> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        _configSource = source.Path;
        _configSet = true;
        _config = config;
        _configErrors = errors;
    }

    /// <summary>Demands that an item with this ID exists, or loading yields no content.</summary>
    public void Require(ContentKey key) => _required.Add(key);

    /// <summary>Validates everything added so far.</summary>
    public ContentLoadResult Build()
    {
        var issues = new List<ContentIssue>(_failures);
        var foldersOk = CheckFolders(issues);

        var dropped = new HashSet<ContentKey>();
        var items = CheckEntries(issues, dropped);
        items = RejectDuplicates(items, issues, dropped);
        var configOk = CheckConfig(issues);
        if (configOk)
        {
            items = RejectOutsideConfig(items, issues, dropped);
        }

        var valid = DropInvalidReferences(items, issues, dropped);
        var requiredOk = true;
        foreach (var key in _required.Distinct().Order(Comparer<ContentKey>.Create(ContentKey.Compare)))
        {
            if (!valid.ContainsKey(key))
            {
                requiredOk = false;
                issues.Add(Error(ContentIssueKind.RequiredMissing, key.ToString(), string.Create(CultureInfo.InvariantCulture, $"Required content '{key}' is missing or was rejected.")));
            }
        }

        issues.Sort(CompareIssues);
        var definitions = new Dictionary<ContentKey, IContentDefinition>(valid);
        LoadedContent? content = foldersOk && configOk && requiredOk ? new LoadedContent(_config!, new ContentRegistry(definitions)) : null;
        return new ContentLoadResult(content, issues);
    }

    private static ContentIssue Error(ContentIssueKind kind, string source, string message) =>
        new(ContentIssueSeverity.Error, kind, source, message);

    private static int CompareIssues(ContentIssue left, ContentIssue right)
    {
        var bySource = string.CompareOrdinal(left.Source, right.Source);
        if (bySource != 0)
        {
            return bySource;
        }

        var byKind = left.Kind.CompareTo(right.Kind);
        return byKind != 0 ? byKind : string.CompareOrdinal(left.Message, right.Message);
    }

    private static bool HasResourceExtension(string fileName) =>
        fileName.EndsWith(".tres", StringComparison.Ordinal) || fileName.EndsWith(".res", StringComparison.Ordinal);

    // Folder problems are bugs in the code's content type list, not data: they make loading fail.
    private bool CheckFolders(List<ContentIssue> issues)
    {
        var before = issues.Count;
        var folders = _folders.OrderBy(f => f.Name, StringComparer.Ordinal).ThenBy(f => f.TypePrefix, StringComparer.Ordinal).ToList();
        foreach (var folder in folders)
        {
            if (!ContentKey.IsValidSegment(folder.Name) || !ContentKey.IsValidSegment(folder.TypePrefix))
            {
                issues.Add(Error(ContentIssueKind.InvalidFolder, folder.Name, string.Create(CultureInfo.InvariantCulture, $"Content folder '{folder.Name}' (type '{folder.TypePrefix}') must use lowercase snake_case for both names.")));
            }

            var clashes = folders.Count(other => !ReferenceEquals(other, folder)
                && (string.Equals(other.Name, folder.Name, StringComparison.Ordinal) || string.Equals(other.TypePrefix, folder.TypePrefix, StringComparison.Ordinal)));
            if (clashes > 0)
            {
                issues.Add(Error(ContentIssueKind.DuplicateFolder, folder.Name, string.Create(CultureInfo.InvariantCulture, $"Content folder '{folder.Name}' (type '{folder.TypePrefix}') shares its name or type prefix with another folder.")));
            }
        }

        return issues.Count == before;
    }

    private List<Item> CheckEntries(List<ContentIssue> issues, HashSet<ContentKey> dropped)
    {
        var items = new List<Item>();
        var sorted = _entries
            .OrderBy(e => e.Folder.Name, StringComparer.Ordinal)
            .ThenBy(e => e.FileName, StringComparer.Ordinal);
        foreach (var entry in sorted)
        {
            var path = new ContentSource(entry.Folder.Name, entry.FileName).Path;
            var key = entry.Definition.Key;
            var failed = false;

            if (!HasResourceExtension(entry.FileName))
            {
                failed = true;
                issues.Add(Error(ContentIssueKind.InvalidFileName, path, "Content files must end in .tres or .res."));
            }

            var stem = Path.GetFileNameWithoutExtension(entry.FileName);
            if (!ContentKey.IsValidSegment(stem))
            {
                failed = true;
                issues.Add(Error(ContentIssueKind.InvalidFileName, path, "The file name must be lowercase snake_case (a-z, 0-9, _; starts with a letter). Exported builds are case-sensitive even if this machine isn't."));
            }

            if (!key.IsValid)
            {
                failed = true;
                issues.Add(Error(ContentIssueKind.InvalidId, path, "The item has no valid ID (<type>.<name>, lowercase snake_case)."));
            }
            else
            {
                if (!string.Equals(key.Type, entry.Folder.TypePrefix, StringComparison.Ordinal))
                {
                    failed = true;
                    issues.Add(Error(ContentIssueKind.WrongFolder, path, string.Create(CultureInfo.InvariantCulture, $"ID '{key}' has type '{key.Type}', but folder '{entry.Folder.Name}' holds '{entry.Folder.TypePrefix}' items.")));
                }

                if (!string.Equals(stem, key.Name, StringComparison.Ordinal))
                {
                    issues.Add(new ContentIssue(ContentIssueSeverity.Warning, ContentIssueKind.FileNameMismatch, path, string.Create(CultureInfo.InvariantCulture, $"The file name should match the ID's name '{key.Name}'.")));
                }
            }

            if (failed)
            {
                if (key.IsValid)
                {
                    dropped.Add(key);
                }
            }
            else
            {
                items.Add(new Item(key, path, entry.Definition));
            }
        }

        return items;
    }

    private static List<Item> RejectDuplicates(List<Item> items, List<ContentIssue> issues, HashSet<ContentKey> dropped)
    {
        var groups = new SortedDictionary<string, List<Item>>(StringComparer.Ordinal);
        foreach (var item in items)
        {
            var text = item.Key.ToString();
            if (!groups.TryGetValue(text, out var group))
            {
                groups[text] = group = [];
            }

            group.Add(item);
        }

        var kept = new List<Item>();
        foreach (var (text, group) in groups)
        {
            if (group.Count == 1)
            {
                kept.Add(group[0]);
                continue;
            }

            dropped.Add(group[0].Key);
            foreach (var item in group)
            {
                var others = string.Join(", ", group.Where(other => !ReferenceEquals(other, item)).Select(other => other.Path).Order(StringComparer.Ordinal));
                issues.Add(Error(ContentIssueKind.DuplicateId, item.Path, string.Create(CultureInfo.InvariantCulture, $"ID '{text}' is also used by {others}.")));
            }
        }

        return kept;
    }

    private static Dictionary<ContentKey, IContentDefinition> DropInvalidReferences(List<Item> items, List<ContentIssue> issues, HashSet<ContentKey> dropped)
    {
        var remaining = items.OrderBy(i => i.Key.ToString(), StringComparer.Ordinal).ToList();
        var valid = remaining.Select(i => i.Key).ToHashSet();
        var references = new List<ContentKey>();
        bool changed;
        do
        {
            changed = false;
            for (var index = 0; index < remaining.Count; index++)
            {
                var item = remaining[index];
                references.Clear();
                item.Definition.CollectReferences(references);
                var failed = false;
                foreach (var reference in references.Distinct().Order(Comparer<ContentKey>.Create(ContentKey.Compare)))
                {
                    if (!reference.IsValid)
                    {
                        failed = true;
                        issues.Add(Error(ContentIssueKind.DanglingReference, item.Path, "A reference is not a valid content ID."));
                    }
                    else if (valid.Contains(reference))
                    {
                        continue;
                    }
                    else if (dropped.Contains(reference))
                    {
                        failed = true;
                        issues.Add(Error(ContentIssueKind.DependsOnInvalid, item.Path, string.Create(CultureInfo.InvariantCulture, $"'{item.Key}' references '{reference}', which was rejected for another problem.")));
                    }
                    else
                    {
                        failed = true;
                        issues.Add(Error(ContentIssueKind.DanglingReference, item.Path, string.Create(CultureInfo.InvariantCulture, $"'{item.Key}' references '{reference}', which doesn't exist.")));
                    }
                }

                if (failed)
                {
                    valid.Remove(item.Key);
                    dropped.Add(item.Key);
                    remaining.RemoveAt(index);
                    index--;
                    changed = true;
                }
            }
        }
        while (changed);

        return remaining.ToDictionary(i => i.Key, i => i.Definition);
    }

    // Content that the (valid) config doesn't allow; dropped before the reference pass so referrers fail too.
    private List<Item> RejectOutsideConfig(List<Item> items, List<ContentIssue> issues, HashSet<ContentKey> dropped)
    {
        var kept = new List<Item>(items.Count);
        var problems = new List<string>();
        foreach (var item in items)
        {
            problems.Clear();
            if (item.Definition is IConfigCheckedContent checkedContent)
            {
                checkedContent.CheckConfig(_config!, problems);
            }

            if (problems.Count == 0)
            {
                kept.Add(item);
                continue;
            }

            dropped.Add(item.Key);
            foreach (var problem in problems)
            {
                issues.Add(Error(ContentIssueKind.OutsideConfig, item.Path, problem));
            }
        }

        return kept;
    }

    private bool CheckConfig(List<ContentIssue> issues)
    {
        if (!_configSet)
        {
            issues.Add(Error(ContentIssueKind.RequiredMissing, ConfigPath, "The global config was not loaded."));
            return false;
        }

        foreach (var error in _configErrors)
        {
            issues.Add(Error(ContentIssueKind.InvalidConfig, _configSource, string.Create(CultureInfo.InvariantCulture, $"{error.Setting}: {error.Message}")));
        }

        if (_config is null && _configErrors.Count == 0)
        {
            issues.Add(Error(ContentIssueKind.InvalidConfig, _configSource, "No config was produced."));
        }

        return _config is not null && _configErrors.Count == 0;
    }

    private sealed record Entry(ContentFolder Folder, string FileName, IContentDefinition Definition);

    private sealed record Item(ContentKey Key, string Path, IContentDefinition Definition);
}
