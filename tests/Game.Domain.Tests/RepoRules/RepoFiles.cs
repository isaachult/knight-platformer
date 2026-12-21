using System.Diagnostics;
using System.Text;

namespace Game.Domain.Tests.RepoRules;

/// <summary>
/// The files the repo-rule tests scan: what git would commit (tracked, plus untracked files that
/// aren't ignored), so ignored folders such as a repo-local NuGet cache or an SDK install don't
/// cause false failures. Without git it falls back to walking the tree, except on CI, where a
/// missing or failing git is an error.
/// </summary>
internal static class RepoFiles
{
    private static readonly string[] SkippedDirectories = [".git", "bin", "obj", ".godot", "TestResults"];

    // One listing per root, so a test run starts `git ls-files` once.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, IReadOnlyList<string>> Cache = new(StringComparer.Ordinal);

    /// <summary>Repo-relative paths with '/' separators, sorted ordinally.</summary>
    public static IReadOnlyList<string> List(string root) =>
        Cache.GetOrAdd(root, key => List(key, string.Equals(Environment.GetEnvironmentVariable("CI"), "true", StringComparison.Ordinal)));

    internal static IReadOnlyList<string> List(string root, bool onCi)
    {
        var listed = TryGitLsFiles(root);
        if (listed is not null)
        {
            return listed;
        }

        if (onCi)
        {
            throw new InvalidOperationException("git ls-files failed on CI; the repo-rule tests need git there.");
        }

        return Walk(root);
    }

    /// <summary>Absolute paths of the listed files whose name matches a simple pattern such as <c>*.props</c>.</summary>
    public static IEnumerable<string> Matching(string root, string pattern) =>
        List(root)
            .Where(relative => System.IO.Enumeration.FileSystemName.MatchesSimpleExpression(pattern, Path.GetFileName(relative), ignoreCase: true))
            .Select(relative => Path.Combine(root, relative));

    // `Process` is allowed here: the test project has no BannedSymbols.txt.
    internal static IReadOnlyList<string>? TryGitLsFiles(string root)
    {
        var start = new ProcessStartInfo("git")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        foreach (var argument in new[] { "-C", root, "ls-files", "-z", "--cached", "--others", "--exclude-standard" })
        {
            start.ArgumentList.Add(argument);
        }

        try
        {
            using var process = Process.Start(start);
            if (process is null)
            {
                return null;
            }

            // Read both pipes on tasks so neither can fill and block, and so the timeout below applies.
            var errors = process.StandardError.ReadToEndAsync();
            var outputTask = process.StandardOutput.ReadToEndAsync();
            if (!process.WaitForExit(TimeSpan.FromSeconds(30)))
            {
                process.Kill(entireProcessTree: true);
                return null;
            }

            errors.GetAwaiter().GetResult();
            var output = outputTask.GetAwaiter().GetResult();
            if (process.ExitCode != 0)
            {
                return null;
            }

            // --cached also lists tracked files that were deleted from disk.
            return output
                .Split('\0', StringSplitOptions.RemoveEmptyEntries)
                .Where(relative => File.Exists(Path.Combine(root, relative)))
                .Order(StringComparer.Ordinal)
                .ToList();
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }

    internal static IReadOnlyList<string> Walk(string root)
    {
        var result = new List<string>();
        var pending = new Stack<string>([root]);
        while (pending.Count > 0)
        {
            var directory = pending.Pop();
            result.AddRange(Directory.EnumerateFiles(directory)
                .Select(file => Path.GetRelativePath(root, file).Replace('\\', '/')));

            foreach (var child in Directory.EnumerateDirectories(directory))
            {
                if (!SkippedDirectories.Contains(Path.GetFileName(child), StringComparer.Ordinal))
                {
                    pending.Push(child);
                }
            }
        }

        result.Sort(StringComparer.Ordinal);
        return result;
    }
}
