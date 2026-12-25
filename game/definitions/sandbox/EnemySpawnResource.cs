using Godot;

namespace Game.Definitions.Sandbox;

/// <summary>One enemy the sandbox spawns: which kind, and where on the ground plane.</summary>
[GlobalClass]
public partial class EnemySpawnResource : Resource
{
    /// <summary>The enemy's ID (<c>enemy.&lt;name&gt;</c>).</summary>
    [Export]
    public string Enemy { get; set; } = string.Empty;

    /// <summary>Where it spawns: ground-plane (x, z) in metres.</summary>
    [Export(PropertyHint.None, "suffix:m")]
    public Vector2 Position { get; set; }
}
