using Godot;

namespace Game.Features.Camera;

/// <summary>
/// A camera target that aims: the camera leans a little toward <see cref="AimDirection"/>, or toward the mouse
/// cursor's place on screen while <see cref="AimsWithCursor"/>.
/// </summary>
/// <remarks>
/// With a cursor the lean must not follow the target's facing: facing comes from the cursor's ray through the
/// camera, so a lean that follows facing moves the camera, which moves the ground under the cursor, which turns
/// the facing again. The cursor's screen position doesn't depend on the camera, so it breaks that loop.
/// </remarks>
public interface ICameraTarget
{
    /// <summary>True while the target aims with the mouse cursor (keyboard and mouse).</summary>
    bool AimsWithCursor { get; }

    /// <summary>Where the target aims on the ground plane, as (x, z): a unit vector, or zero for no aim.</summary>
    Vector2 AimDirection { get; }
}
