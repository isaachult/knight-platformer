using Godot;

namespace Game.Definitions.Camera;

/// <summary>
/// The camera's tunables: the one instance is <c>res://content/camera/camera_settings.tres</c>.
/// Presentation only, so the domain never reads these numbers (they are not part of GameConfig).
/// </summary>
/// <remarks>
/// Properties are left at C# defaults (0); the .tres alone decides the numbers. The range hints only
/// guide the inspector; <c>CameraRigMath</c> validates.
/// </remarks>
[GlobalClass]
public partial class CameraSettingsResource : Resource
{
    /// <summary>The framings to choose from; the first is the default. At least one.</summary>
    [Export]
    public Godot.Collections.Array<CameraPresetResource> Presets { get; set; } = [];

    /// <summary>Seconds for the camera to close half the distance to where it should be. 0 snaps.</summary>
    [Export(PropertyHint.Range, "0,1,0.01,suffix:s")]
    public float FollowHalfLife { get; set; }

    /// <summary>How far the camera leans toward the aim direction, in metres.</summary>
    [Export(PropertyHint.Range, "0,5,0.05,suffix:m")]
    public float AimLead { get; set; }

    /// <summary>Seconds for the lean to close half the gap when the aim changes. 0 snaps.</summary>
    [Export(PropertyHint.Range, "0,2,0.01,suffix:s")]
    public float AimLeadHalfLife { get; set; }

    /// <summary>Largest shake offset at full trauma, in metres in the screen plane.</summary>
    [Export(PropertyHint.Range, "0,2,0.01,suffix:m")]
    public float ShakeMaxOffset { get; set; }

    /// <summary>How much trauma (0 to 1) fades per second.</summary>
    [Export(PropertyHint.Range, "0,10,0.05,suffix:/s")]
    public float ShakeDecayPerSecond { get; set; }

    /// <summary>How fast the shake wobbles, in hertz.</summary>
    [Export(PropertyHint.Range, "0,60,0.5,suffix:Hz")]
    public float ShakeFrequency { get; set; }
}
