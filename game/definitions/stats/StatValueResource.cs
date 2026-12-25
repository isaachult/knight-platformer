using Godot;

namespace Game.Definitions.Stats;

/// <summary>
/// One stat and a value for it, embedded in other content (a player's base stats). Pick the stat file in
/// the inspector rather than typing its ID.
/// </summary>
[GlobalClass]
public partial class StatValueResource : Resource
{
    /// <summary>The stat; null is a content error.</summary>
    [Export]
    public StatResource? Stat { get; set; }

    /// <summary>The value. Godot leaves out 0, so a missing line means 0.</summary>
    [Export]
    public float Value { get; set; }
}
