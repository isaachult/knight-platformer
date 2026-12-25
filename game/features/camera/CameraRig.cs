using System.Collections.Generic;
using System.Globalization;
using Game.Definitions.Camera;
using Godot;

namespace Game.Features.Camera;

/// <summary>
/// The fixed-angle camera: follows <see cref="Target"/> smoothly, leans toward its aim (when the target is an
/// <see cref="ICameraTarget"/>) and shakes on request (<see cref="AddShake"/>). The angle, distance and
/// projection come from the current preset in <see cref="Settings"/>; the player can't rotate the camera.
/// </summary>
/// <remarks>
/// <para>
/// A visual follower (decision 0012): it moves in <c>_Process</c>, reads the target's interpolated transform,
/// and the camera's physics interpolation is off (set in the scene).
/// </para>
/// <para>
/// The shake moves only the camera, in its own screen plane; the point it follows doesn't shake.
/// </para>
/// <para>
/// Not a <c>[Tool]</c> script: in the editor, loading a tool script whose exported resource type is a C# class
/// logs an InvalidCastException during import, which CI treats as a failure. The pose saved on the scene's
/// Camera3D is only an editor preview; <c>_Ready</c> overwrites it.
/// </para>
/// </remarks>
public partial class CameraRig : Node3D
{
    private readonly ScreenShake _shake = new();
    private Camera3D? _camera;
    private ICameraTarget? _aimingTarget;
    private Vector3 _offset;
    private Vector3 _focus;
    private Vector2 _lead;
    private bool _valid;

    [Export]
    public CameraSettingsResource Settings { get; set; } = null!;

    [Export]
    public Node3D Target { get; set; } = null!;

    /// <summary>The index of the current preset in <see cref="CameraSettingsResource.Presets"/>.</summary>
    public int PresetIndex { get; private set; }

    /// <summary>The current preset's name, for the dev overlay; empty before the camera is set up.</summary>
    public string PresetName => _valid ? Settings.Presets[PresetIndex].Name : string.Empty;

    /// <summary>The current shake trauma, 0 to 1.</summary>
    public float ShakeTrauma => _shake.Trauma;

    public override void _Ready()
    {
        _camera = GetNodeOrNull<Camera3D>("Camera3D");
        _valid = Validate();
        if (!_valid)
        {
            return;
        }

        _aimingTarget = Target as ICameraTarget;
        _focus = Target.GlobalPosition;
        ApplyPreset(0);
    }

    public override void _Process(double delta)
    {
        if (!_valid)
        {
            return;
        }

        var dt = (float)delta;
        var aim = AimFor(_aimingTarget);
        _lead = CameraRigMath.Follow(_lead, aim * Settings.AimLead, Settings.AimLeadHalfLife, dt);
        var wanted = Target.GetGlobalTransformInterpolated().Origin + new Vector3(_lead.X, 0f, _lead.Y);
        _focus = CameraRigMath.Follow(_focus, wanted, Settings.FollowHalfLife, dt);

        var shake = _shake.Update(dt, Settings.ShakeDecayPerSecond, Settings.ShakeMaxOffset, Settings.ShakeFrequency);
        var basis = _camera!.GlobalBasis;
        _camera.GlobalPosition = _focus + _offset + (basis.X * shake.X) + (basis.Y * shake.Y);
    }

    // With a cursor, lean toward where it is on screen, not the target's facing (see ICameraTarget).
    private Vector2 AimFor(ICameraTarget? target)
    {
        if (target is null)
        {
            return Vector2.Zero;
        }

        if (!target.AimsWithCursor)
        {
            return target.AimDirection;
        }

        var viewport = GetViewport();
        return CameraRigMath.CursorLean(viewport.GetMousePosition(), viewport.GetVisibleRect().Size);
    }

    /// <summary>Adds screen-shake trauma (0 to 1; the total is capped at 1).</summary>
    public void AddShake(float trauma) => _shake.Add(trauma);

    /// <summary>Switches to the next preset, wrapping around. Does nothing if the camera isn't set up.</summary>
    public void NextPreset()
    {
        if (_valid)
        {
            ApplyPreset((PresetIndex + 1) % Settings.Presets.Count);
        }
    }

    private void ApplyPreset(int index)
    {
        PresetIndex = index;
        var preset = Settings.Presets[index];
        var camera = _camera!;
        camera.Projection = preset.Projection;
        camera.Fov = preset.FieldOfViewDegrees;
        camera.Size = preset.OrthographicSize;
        _offset = CameraRigMath.OffsetFor(preset.PitchDegrees, preset.Distance);
        camera.GlobalPosition = _focus + _offset;
        camera.LookAt(_focus, Vector3.Up);
        camera.ResetPhysicsInterpolation();
    }

    private bool Validate()
    {
        if (_camera is null || Settings is null || Target is null)
        {
            GD.PushError("CameraRig needs a Camera3D child, Settings and Target.");
            return false;
        }

        var problems = new List<string>();
        if (Settings.Presets.Count == 0)
        {
            problems.Add("Camera settings need at least one preset.");
        }

        for (var i = 0; i < Settings.Presets.Count; i++)
        {
            var preset = Settings.Presets[i];
            if (preset is null)
            {
                problems.Add(string.Create(CultureInfo.InvariantCulture, $"Camera preset {i + 1} is empty."));
                continue;
            }

            CameraRigMath.Validate(
                preset.Projection,
                preset.PitchDegrees,
                preset.Distance,
                preset.FieldOfViewDegrees,
                preset.OrthographicSize,
                problems);
        }

        CameraRigMath.ValidateMotion(
            Settings.FollowHalfLife,
            Settings.AimLead,
            Settings.AimLeadHalfLife,
            Settings.ShakeMaxOffset,
            Settings.ShakeDecayPerSecond,
            Settings.ShakeFrequency,
            problems);

        foreach (var problem in problems)
        {
            GD.PushError(problem);
        }

        return problems.Count == 0;
    }
}
