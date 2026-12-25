using Game.Features.Input;
using Godot;

namespace Game.Definitions.Input;

/// <summary>
/// Input tunables that aren't per-action: the one instance is <c>res://content/input/input_settings.tres</c>.
/// Stick deadzones live in the input map. Properties are left at C# defaults; the .tres decides.
/// </summary>
[GlobalClass]
public partial class InputSettingsResource : Resource
{
    /// <summary>Mouse movement per event (screen pixels, independent of window stretch) below which it doesn't count as the player switching to mouse.</summary>
    [Export(PropertyHint.Range, "0,50,0.5,suffix:px")]
    public float MouseMotionThreshold { get; set; }

    /// <summary>Whether controller aim assist is on.</summary>
    [Export]
    public bool AimAssistEnabled { get; set; }

    /// <summary>Half-angle of the cone around the stick's aim in which an enemy pulls it.</summary>
    [Export(PropertyHint.Range, "0,90,0.5,suffix:°")]
    public float AimAssistConeDegrees { get; set; }

    /// <summary>How far an enemy can be and still pull the aim.</summary>
    [Export(PropertyHint.Range, "0,30,0.5,suffix:m")]
    public float AimAssistRange { get; set; }

    /// <summary>How much of the angle to the enemy the aim turns by (0 none, 1 straight at it).</summary>
    [Export(PropertyHint.Range, "0,1,0.05")]
    public float AimAssistStrength { get; set; }

    /// <summary>The aim assist values as one setting.</summary>
    public AimAssistSettings AimAssist => new(AimAssistEnabled, AimAssistConeDegrees, AimAssistRange, AimAssistStrength);
}
