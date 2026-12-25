using Godot;

namespace Game.Features.Camera;

/// <summary>A camera target that aims: the camera leans a little toward <see cref="AimDirection"/>.</summary>
public interface ICameraTarget
{
    /// <summary>Where the target aims on the ground plane, as (x, z): a unit vector, or zero for no aim.</summary>
    Vector2 AimDirection { get; }
}
