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
        Assert.Equal("*res://app/GameRoot.cs", autoloads["GameRoot"].Trim('"'));
    }
}
