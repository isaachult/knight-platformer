using Godot;

namespace Game.Definitions.Camera;

/// <summary>
/// The camera's tunables: the one instance is <c>res://content/camera/camera_settings.tres</c>.
/// Presentation only, so the domain never reads these numbers (they are not part of GameConfig).
/// </summary>
/// <remarks>
/// Properties are left at C# defaults (0); the .tres alone decides the numbers. The range hints only
/// guide the inspector; <c>CameraRigMath.Validate</c> is the authority.
/// </remarks>
[GlobalClass]
public partial class CameraSettingsResource : Resource
{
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
