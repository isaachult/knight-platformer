namespace Game.Domain.Tests.RepoRules;

/// <summary>Architecture rule: the only autoload is GameRoot, the composition root.</summary>
public class AutoloadTests
{
    [Fact]
    public void Only_GameRoot_is_an_autoload()
    {
        var autoloads = ProjectGodotFile.Section("autoload");

        Assert.Equal(["GameRoot"], autoloads.Keys);
        // "*" makes it a node that is instantiated, not just a script that is loaded.
        // The editor may rewrite the path as the script's uid; then it must be the uid in GameRoot.cs.uid.
        var value = autoloads["GameRoot"].Trim('"');
        if (value.StartsWith("*uid://", StringComparison.Ordinal))
        {
            var uidFile = Path.Combine(RepoRoot.Find(), "game", "app", "GameRoot.cs.uid");
            Assert.Equal("*" + File.ReadAllText(uidFile).Trim(), value);
        }
        else
        {
            Assert.Equal("*res://app/GameRoot.cs", value);
        }
    }
}
