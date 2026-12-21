using System.Collections.Generic;
using System.Globalization;
using Godot;

namespace Game.Features.Camera;

/// <summary>
/// The camera rig's arithmetic and checks, free of engine objects so plain tests can run it.
/// </summary>
public static class CameraRigMath
{
    private const float MinPitchDegrees = 10f;
    private const float MaxPitchDegrees = 89f;
    private const float MaxFieldOfViewDegrees = 179f;

    /// <summary>
    /// Where the camera sits relative to its target: <paramref name="distance"/> away, raised by
    /// <paramref name="pitchDegrees"/> above the ground, on the +Z side (so it looks toward -Z).
    /// </summary>
    public static Vector3 OffsetFor(float pitchDegrees, float distance)
    {
        var pitch = Mathf.DegToRad(pitchDegrees);
        return new Vector3(0f, distance * Mathf.Sin(pitch), distance * Mathf.Cos(pitch));
    }

    /// <summary>Adds one message to <paramref name="problems"/> for every value that is unusable.</summary>
    public static void Validate(
        Camera3D.ProjectionType projection,
        float pitchDegrees,
        float distance,
        float fieldOfViewDegrees,
        float orthographicSize,
        List<string> problems)
    {
        if (projection is not (Camera3D.ProjectionType.Perspective or Camera3D.ProjectionType.Orthogonal))
        {
            problems.Add(string.Create(CultureInfo.InvariantCulture, $"Camera projection {projection} is not supported; use Perspective or Orthogonal."));
        }

        if (!(pitchDegrees >= MinPitchDegrees && pitchDegrees <= MaxPitchDegrees))
        {
            problems.Add(string.Create(CultureInfo.InvariantCulture, $"Camera pitch {pitchDegrees} must be between {MinPitchDegrees} and {MaxPitchDegrees} degrees."));
        }

        if (!(float.IsFinite(distance) && distance > 0f))
        {
            problems.Add(string.Create(CultureInfo.InvariantCulture, $"Camera distance {distance} must be greater than 0."));
        }

        if (projection == Camera3D.ProjectionType.Perspective
            && !(fieldOfViewDegrees > 0f && fieldOfViewDegrees <= MaxFieldOfViewDegrees))
        {
            problems.Add(string.Create(CultureInfo.InvariantCulture, $"Camera field of view {fieldOfViewDegrees} must be above 0 and at most {MaxFieldOfViewDegrees} degrees."));
        }

        if (projection == Camera3D.ProjectionType.Orthogonal && !(float.IsFinite(orthographicSize) && orthographicSize > 0f))
        {
            problems.Add(string.Create(CultureInfo.InvariantCulture, $"Camera orthographic size {orthographicSize} must be greater than 0."));
        }
    }
}
