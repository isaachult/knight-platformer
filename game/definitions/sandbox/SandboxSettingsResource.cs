using Godot;

namespace Game.Definitions.Sandbox;

/// <summary>
/// What the sandbox (the POC test arena) spawns: the one instance is
/// <c>res://content/sandbox/sandbox_settings.tres</c>. Dev content; the game proper never reads it. Weapon
/// and enemy spawns join when those content types exist (#30, #33).
/// </summary>
[GlobalClass]
public partial class SandboxSettingsResource : Resource
{
    /// <summary>The player to spawn, as a player ID (<c>player.default</c>).</summary>
    [Export]
    public string Player { get; set; } = string.Empty;
}
