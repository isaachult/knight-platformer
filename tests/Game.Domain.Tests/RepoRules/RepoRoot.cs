namespace Game.Domain.Tests.RepoRules;

/// <summary>Finds the repository root: the nearest directory above the test binaries with Game.sln.</summary>
internal static class RepoRoot
{
    public static string Find()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Game.sln")))
            {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException($"No Game.sln found above {AppContext.BaseDirectory}.");
    }
}
