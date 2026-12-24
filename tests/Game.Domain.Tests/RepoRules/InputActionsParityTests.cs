using System.Reflection;
using Game.App;

namespace Game.Domain.Tests.RepoRules;

/// <summary>Keeps <c>InputActions</c> equal to the actions in <c>[input]</c> in <c>project.godot</c>.</summary>
public class InputActionsParityTests
{
    private static readonly string[] Constants = typeof(InputActions)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Where(f => f.IsLiteral)
        .Select(f => (string)f.GetRawConstantValue()!)
        .ToArray();

    // Godot's built-in ui_* actions may be listed too; the game doesn't name them.
    // Section reads each action by its first line (a multi-line value is one key), so keys are action names.
    private static readonly string[] Actions = ProjectGodotFile.Section("input").Keys
        .Where(k => !k.StartsWith("ui_", StringComparison.Ordinal))
        .ToArray();

    [Fact]
    public void Every_constant_is_a_defined_action()
    {
        Assert.Empty(Constants.Except(Actions, StringComparer.Ordinal));
    }

    [Fact]
    public void Every_defined_action_has_a_constant()
    {
        Assert.Empty(Actions.Except(Constants, StringComparer.Ordinal));
    }

    [Fact]
    public void Constants_are_unique()
    {
        Assert.Equal(Constants.Length, Constants.Distinct(StringComparer.Ordinal).Count());
    }
}
