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

    /// <summary>
    /// The fraction of the remaining gap to close this frame so that half of it closes every
    /// <paramref name="halfLifeSeconds"/>, whatever the frame rate. A half-life of 0 or less snaps (1).
    /// </summary>
    public static float SmoothingFactor(float halfLifeSeconds, float deltaSeconds)
    {
        if (!(halfLifeSeconds > 0f))
        {
            return 1f;
        }

        return deltaSeconds > 0f ? 1f - Mathf.Pow(2f, -deltaSeconds / halfLifeSeconds) : 0f;
    }

    /// <summary>Moves <paramref name="current"/> toward <paramref name="target"/> with <see cref="SmoothingFactor"/>.</summary>
    public static Vector3 Follow(Vector3 current, Vector3 target, float halfLifeSeconds, float deltaSeconds) =>
        current.Lerp(target, SmoothingFactor(halfLifeSeconds, deltaSeconds));

    /// <summary>Moves <paramref name="current"/> toward <paramref name="target"/> with <see cref="SmoothingFactor"/>.</summary>
    public static Vector2 Follow(Vector2 current, Vector2 target, float halfLifeSeconds, float deltaSeconds) =>
        current.Lerp(target, SmoothingFactor(halfLifeSeconds, deltaSeconds));

    /// <summary>
    /// The lean direction for a mouse cursor, on the ground plane as (x, z): the cursor's offset from the
    /// screen centre, divided by half the screen height (so the top and bottom edges are 1) and capped at
    /// length 1. Screen right is +x and screen down is +z, since the camera looks toward -Z. Zero for an
    /// empty viewport or a non-finite position.
    /// </summary>
    public static Vector2 CursorLean(Vector2 cursor, Vector2 viewportSize)
    {
        if (!(viewportSize.X > 0f && viewportSize.Y > 0f) || !float.IsFinite(cursor.X) || !float.IsFinite(cursor.Y))
        {
            return Vector2.Zero;
        }

        var lean = (cursor - (viewportSize / 2f)) / (viewportSize.Y / 2f);
        return lean.LengthSquared() > 1f ? lean.Normalized() : lean;
    }

    /// <summary>Adds one message to <paramref name="problems"/> for every follow or shake value that is unusable.</summary>
    public static void ValidateMotion(
        float followHalfLife,
        float aimLead,
        float aimLeadHalfLife,
        float shakeMaxOffset,
        float shakeDecayPerSecond,
        float shakeFrequency,
        List<string> problems)
    {
        RequireNotNegative(followHalfLife, "follow half-life", problems);
        RequireNotNegative(aimLead, "aim lead", problems);
        RequireNotNegative(aimLeadHalfLife, "aim lead half-life", problems);
        RequireNotNegative(shakeMaxOffset, "shake max offset", problems);
        RequireNotNegative(shakeDecayPerSecond, "shake decay", problems);
        RequireNotNegative(shakeFrequency, "shake frequency", problems);
    }

    private static void RequireNotNegative(float value, string name, List<string> problems)
    {
        if (!(float.IsFinite(value) && value >= 0f))
        {
            problems.Add(string.Create(CultureInfo.InvariantCulture, $"Camera {name} {value} must be 0 or more."));
        }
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
