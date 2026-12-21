using Godot;

namespace Game.Definitions.Input;

/// <summary>
/// Input tunables that aren't per-action: the one instance is <c>res://content/input/input_settings.tres</c>.
/// Stick deadzones live in the input map. The property is left at the C# default (0); the .tres decides.
/// </summary>
[GlobalClass]
public partial class InputSettingsResource : Resource
{
    /// <summary>Mouse movement per event (screen pixels, independent of window stretch) below which it doesn't count as the player switching to mouse.</summary>
    [Export(PropertyHint.Range, "0,50,0.5,suffix:px")]
    public float MouseMotionThreshold { get; set; }
}
