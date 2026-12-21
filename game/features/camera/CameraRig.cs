using System.Collections.Generic;
using Game.Definitions.Camera;
using Godot;

namespace Game.Features.Camera;

/// <summary>
/// Places the child <see cref="Camera3D"/> at a fixed angle and distance from <see cref="Target"/>
/// and points it at the target. The numbers come from <see cref="Settings"/>. It doesn't follow
/// the target yet.
/// </summary>
[Tool]
public partial class CameraRig : Node3D
{
    private Camera3D? _camera;

    [Export]
    public CameraSettingsResource Settings { get; set; } = null!;

    [Export]
    public Node3D Target { get; set; } = null!;

    public override void _Ready()
    {
        _camera = GetNodeOrNull<Camera3D>("Camera3D");
        Apply();
    }

    private void Apply()
    {
        // Unassigned exports are normal while editing, so stay quiet there.
        if (_camera is null || Settings is null || Target is null)
        {
            if (!Engine.IsEditorHint())
            {
                GD.PushError("CameraRig needs a Camera3D child, Settings and Target.");
            }

            return;
        }

        var problems = new List<string>();
        CameraRigMath.Validate(
            Settings.Projection,
            Settings.PitchDegrees,
            Settings.Distance,
            Settings.FieldOfViewDegrees,
            Settings.OrthographicSize,
            problems);
        if (problems.Count > 0)
        {
            foreach (var problem in problems)
            {
                GD.PushError(problem);
            }

            return;
        }

        _camera.Projection = Settings.Projection;
        _camera.Fov = Settings.FieldOfViewDegrees;
        _camera.Size = Settings.OrthographicSize;

        var targetPosition = Target.GlobalPosition;
        _camera.GlobalPosition = targetPosition + CameraRigMath.OffsetFor(Settings.PitchDegrees, Settings.Distance);
        _camera.LookAt(targetPosition, Vector3.Up);
        _camera.ResetPhysicsInterpolation();
    }
}
