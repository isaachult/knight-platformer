using Godot;

namespace Game.Definitions.Camera;

/// <summary>
/// One camera framing: projection, angle and distance. <see cref="CameraSettingsResource.Presets"/> lists
/// them; the first is the default, and the dev key <c>dev_camera_preset</c> cycles through them.
/// </summary>
/// <remarks>Properties are left at C# defaults; the .tres decides. <c>CameraRigMath.Validate</c> checks them.</remarks>
[GlobalClass]
public partial class CameraPresetResource : Resource
{
    /// <summary>Shown in the dev overlay (developer text, not translated).</summary>
    [Export]
    public string Name { get; set; } = string.Empty;

    [Export]
    public Camera3D.ProjectionType Projection { get; set; }

    [Export(PropertyHint.Range, "10,89,0.5,suffix:°")]
    public float PitchDegrees { get; set; }

    [Export(PropertyHint.Range, "1,100,0.1,suffix:m")]
    public float Distance { get; set; }

    [Export(PropertyHint.Range, "1,179,0.5,suffix:°")]
    public float FieldOfViewDegrees { get; set; }

    [Export(PropertyHint.Range, "0.1,100,0.1,suffix:m")]
    public float OrthographicSize { get; set; }
}
