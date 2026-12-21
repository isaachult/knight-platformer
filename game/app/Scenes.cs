namespace Game.App;

/// <summary>Paths of the scenes the game opens. Written once here, never inline (#114).</summary>
public static class Scenes
{
    /// <summary>The empty scene Godot starts with; the router opens the first real scene from it.</summary>
    public const string Boot = "res://scenes/boot.tscn";

    /// <summary>The placeholder arena.</summary>
    public const string Sandbox = "res://features/sandbox/sandbox.tscn";

    /// <summary>Shown instead of the game when it cannot start.</summary>
    public const string ErrorScreen = "res://features/errors/error_screen.tscn";
}
