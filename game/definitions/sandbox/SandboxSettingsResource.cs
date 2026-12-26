using Godot;

namespace Game.Definitions.Sandbox;

/// <summary>
/// What the sandbox (the POC test arena) spawns: the one instance is
/// <c>res://content/sandbox/sandbox_settings.tres</c>. Dev content; the game proper never reads it.
/// Number properties are left at the C# default (0); the .tres decides.
/// </summary>
[GlobalClass]
public partial class SandboxSettingsResource : Resource
{
    /// <summary>The player to spawn, as a player ID (<c>player.default</c>).</summary>
    [Export]
    public string Player { get; set; } = string.Empty;

    /// <summary>The player's weapon, as a weapon ID (<c>weapon.needle_sword</c>); empty for none.</summary>
    [Export]
    public string Weapon { get; set; } = string.Empty;

    /// <summary>
    /// The player's skills, as skill IDs (<c>skill.needle_throw</c>), in slot order; an empty entry leaves its slot
    /// empty. At most the config's skill slot count.
    /// </summary>
    [Export]
    public Godot.Collections.Array<string> Skills { get; set; } = [];

    /// <summary>After the player is defeated, how long until the arena restarts (game time, so hitstop adds to it).</summary>
    [Export(PropertyHint.Range, "0,10,0.1,suffix:s")]
    public float RestartDelaySeconds { get; set; }

    /// <summary>The enemies to spawn (again on <c>dev_respawn</c>).</summary>
    [Export]
    public Godot.Collections.Array<EnemySpawnResource?> Enemies { get; set; } = [];

    /// <summary>Damage the dev damage zone deals per hit (a hazard on the enemy team), for testing dodges.</summary>
    [Export(PropertyHint.Range, "0,1000,1")]
    public float DamageZoneDamage { get; set; }

    /// <summary>Seconds between the damage zone's hits on a player who stays inside.</summary>
    [Export(PropertyHint.Range, "0,10,0.05,suffix:s")]
    public float DamageZoneRepeatSeconds { get; set; }
}
