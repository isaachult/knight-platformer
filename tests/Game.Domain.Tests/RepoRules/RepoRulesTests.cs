using System.Text.RegularExpressions;

namespace Game.Domain.Tests.RepoRules;

/// <summary>
/// Guards the analyzer setup itself (#16): the rules that keep the game deterministic and
/// culture-proof can't be switched off quietly.
/// </summary>
public partial class RepoRulesTests
{
    private static readonly string[] AlwaysErrorRules =
        ["RS0030", "CA1304", "CA1305", "CA1307", "CA1309", "CA1310", "CA1311"];

    /// <summary>Files (repo-relative, '/' separators) allowed to suppress RS0030, with a justification.</summary>
    private static readonly HashSet<string> Rs0030SuppressionAllowlist = new(StringComparer.Ordinal)
    {
        // "game/.../CosmeticRandom.cs" once it exists.
    };

    private static readonly string[] SkippedDirectories = [".git", "bin", "obj", ".godot", "TestResults"];

    [Fact]
    public void The_root_editorconfig_is_the_only_one()
    {
        var root = RepoRoot.Find();

        var editorConfigs = SourceFiles(root, ".editorconfig").Select(path => RelativePath(root, path)).ToList();

        Assert.Equal([".editorconfig"], editorConfigs);
    }

    [Fact]
    public void No_globalconfig_files_override_severities()
    {
        var root = RepoRoot.Find();

        var globalConfigs = SourceFiles(root, "*.globalconfig").Select(path => RelativePath(root, path)).ToList();

        Assert.Empty(globalConfigs);
    }

    [Fact]
    public void Banned_api_and_culture_rules_are_errors_in_the_editorconfig()
    {
        var root = RepoRoot.Find();
        var lines = File.ReadAllLines(Path.Combine(root, ".editorconfig"));
        var settings = lines
            .Select(line => SeverityLine().Match(line))
            .Where(match => match.Success)
            .Select(match => (Rule: match.Groups["rule"].Value, Severity: match.Groups["severity"].Value))
            .ToList();

        foreach (var rule in AlwaysErrorRules)
        {
            var forRule = settings.Where(s => s.Rule == rule).ToList();
            Assert.True(forRule.Count > 0, $"{rule} must be set to error in .editorconfig.");
            Assert.All(forRule, s => Assert.True(s.Severity == "error", $"{rule} must stay 'error', found '{s.Severity}'."));
        }
    }

    [Fact]
    public void Build_files_never_mention_the_always_error_rules()
    {
        // A NoWarn or WarningsNotAsErrors entry would weaken them.
        var root = RepoRoot.Find();
        var buildFiles = SourceFiles(root, "*.csproj")
            .Concat(SourceFiles(root, "*.props"))
            .Concat(SourceFiles(root, "*.targets"));

        var offenders = buildFiles
            .Where(path => AlwaysErrorRules.Any(rule => File.ReadAllText(path).Contains(rule, StringComparison.Ordinal)))
            .Select(path => RelativePath(root, path))
            .ToList();

        Assert.Empty(offenders);
    }

    [Fact]
    public void Rs0030_is_only_suppressed_in_allowlisted_files()
    {
        var root = RepoRoot.Find();

        var offenders = SourceFiles(root, "*.cs")
            .Where(path => Rs0030Suppression().IsMatch(File.ReadAllText(path)))
            .Select(path => RelativePath(root, path))
            .Where(path => !Rs0030SuppressionAllowlist.Contains(path))
            .ToList();

        Assert.Empty(offenders);
    }

    [Fact]
    public void Suppression_pattern_detects_pragma_and_attribute_forms()
    {
        var rule = "RS" + "0030";
        Assert.Matches(Rs0030Suppression(), "#pragma warning disable " + rule + " // reason");
        Assert.Matches(Rs0030Suppression(), "#pragma warning disable CA1000, " + rule);
        Assert.Matches(Rs0030Suppression(), "[SuppressMessage(\"ApiDesign\", \"" + rule + ":Do not use banned APIs\", Justification = \"x\")]");
        Assert.Matches(Rs0030Suppression(), "[assembly: SuppressMessage(\"ApiDesign\", \"" + rule + "\")]");
        Assert.DoesNotMatch(Rs0030Suppression(), "#pragma warning disable CA1031");
    }

    private static IEnumerable<string> SourceFiles(string root, string pattern)
    {
        var pending = new Stack<string>([root]);
        while (pending.Count > 0)
        {
            var directory = pending.Pop();
            foreach (var file in Directory.EnumerateFiles(directory, pattern))
            {
                yield return file;
            }

            foreach (var child in Directory.EnumerateDirectories(directory))
            {
                if (!SkippedDirectories.Contains(Path.GetFileName(child), StringComparer.Ordinal))
                {
                    pending.Push(child);
                }
            }
        }
    }

    private static string RelativePath(string root, string path) =>
        Path.GetRelativePath(root, path).Replace('\\', '/');

    [GeneratedRegex(@"^\s*dotnet_diagnostic\.(?<rule>[A-Z]+[0-9]+)\.severity\s*=\s*(?<severity>\w+)", RegexOptions.CultureInvariant)]
    private static partial Regex SeverityLine();

    // Built from parts so this file doesn't contain the pattern it looks for.
    [GeneratedRegex("(#pragma\\s+warning\\s+disable[^\\n]*|SuppressMessage\\s*\\([^)]*)RS" + "0030", RegexOptions.CultureInvariant)]
    private static partial Regex Rs0030Suppression();
}
