using System.Diagnostics;

namespace Game.Domain.Tests.RepoRules;

/// <summary>The repo-rule file listing follows git, and only walks the tree when there is no repository.</summary>
public class RepoFilesTests
{
    private static readonly bool GitAvailable = Probe();

    [Fact]
    public void Git_listing_leaves_out_ignored_folders()
    {
        WithTempRepo(dir =>
        {
            Write(dir, ".gitignore", "ignored/\n");
            Write(dir, "ignored/.editorconfig", "x");
            Write(dir, "kept/.editorconfig", "x");
            Git(dir, "add", "-A");

            var matches = RepoFiles.Matching(dir, ".editorconfig").Select(path => Path.GetRelativePath(dir, path).Replace('\\', '/')).ToList();

            Assert.Equal(["kept/.editorconfig"], matches);
        });
    }

    [Fact]
    public void Git_listing_includes_untracked_files_that_are_not_ignored()
    {
        WithTempRepo(dir =>
        {
            Write(dir, "new/thing.props", "x");

            Assert.Contains("new/thing.props", RepoFiles.TryGitLsFiles(dir)!);
        });
    }

    [Fact]
    public void Git_listing_leaves_out_tracked_files_deleted_from_disk()
    {
        WithTempRepo(dir =>
        {
            Write(dir, "gone.props", "x");
            Write(dir, "stays.props", "x");
            Git(dir, "add", "-A");
            File.Delete(Path.Combine(dir, "gone.props"));

            Assert.Equal(["stays.props"], RepoFiles.TryGitLsFiles(dir));
        });
    }

    [Fact]
    public void Walk_is_used_outside_a_git_repository()
    {
        var dir = NewTempDirectory();
        try
        {
            Write(dir, "a/.editorconfig", "x");
            Write(dir, "bin/skipped.cs", "x");
            Write(dir, "obj/skipped.cs", "x");

            Assert.Equal(["a/.editorconfig"], RepoFiles.Walk(dir));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    private static void WithTempRepo(Action<string> body)
    {
        RequireGit();
        var dir = NewTempDirectory();
        try
        {
            Git(dir, "init", "-q");
            body(dir);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    private static void RequireGit()
    {
        if (GitAvailable)
        {
            return;
        }

        // CI has git; a machine without it skips these rather than failing.
        Assert.False(
            string.Equals(Environment.GetEnvironmentVariable("CI"), "true", StringComparison.Ordinal),
            "git is required on CI.");
        Assert.Skip("git is not available.");
    }

    private static string NewTempDirectory()
    {
        var dir = Path.Combine(Path.GetTempPath(), "repo-files-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    private static void Write(string dir, string relative, string content)
    {
        var path = Path.Combine(dir, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }

    private static void Git(string dir, params string[] arguments)
    {
        var start = new ProcessStartInfo("git") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
        start.ArgumentList.Add("-C");
        start.ArgumentList.Add(dir);
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start)!;
        process.StandardOutput.ReadToEnd();
        process.StandardError.ReadToEnd();
        process.WaitForExit();
        Assert.Equal(0, process.ExitCode);
    }

    private static bool Probe()
    {
        try
        {
            var start = new ProcessStartInfo("git", "--version") { UseShellExecute = false, RedirectStandardOutput = true };
            using var process = Process.Start(start);
            process?.StandardOutput.ReadToEnd();
            process?.WaitForExit();
            return process?.ExitCode == 0;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return false;
        }
    }
}
