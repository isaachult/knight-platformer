using Game.Features.Input;
using Godot;

namespace Game.Features.Player;

/// <summary>
/// Engine-free facing rules on the ground plane: which way the player faces, from the cursor or the right
/// stick, and the model's yaw for it. Facing is a unit vector; attacks will go that way.
/// </summary>
public static class PlayerFacing
{
    /// <summary>Facing before any aim input: down the screen, toward the camera.</summary>
    public static readonly Vector2 Initial = new(0f, 1f);

    // A cursor closer to the player than this (m) gives no stable direction, so the facing stays.
    // A precision limit, not a design number.
    private const float MinCursorDistance = 0.05f;

    /// <summary>
    /// The new facing. Keyboard and mouse: toward the cursor's point on the ground. Controller: the right
    /// stick's direction, else the movement direction. Otherwise (cursor off the ground or on the player, no
    /// stick or movement) the previous facing stays.
    /// </summary>
    /// <param name="device">The device the player used last.</param>
    /// <param name="cursorOnGround">Whether the cursor's ray hit the ground.</param>
    /// <param name="cursorPoint">Where it hit, on the plane.</param>
    /// <param name="position">The player's position on the plane.</param>
    /// <param name="stick">The right stick, deadzone already applied (zero inside it).</param>
    /// <param name="moveInput">The movement input.</param>
    /// <param name="previous">The facing so far.</param>
    public static Vector2 Resolve(
        InputDevice device,
        bool cursorOnGround,
        Vector2 cursorPoint,
        Vector2 position,
        Vector2 stick,
        Vector2 moveInput,
        Vector2 previous)
    {
        if (device == InputDevice.KeyboardMouse)
        {
            var toCursor = cursorPoint - position;
            return cursorOnGround && toCursor.Length() >= MinCursorDistance ? toCursor.Normalized() : previous;
        }

        if (AimMath.TryStickDirection(stick, 0f, out var aim))
        {
            return aim;
        }

        return AimMath.TryStickDirection(moveInput, 0f, out var move) ? move : previous;
    }

    /// <summary>
    /// The yaw (rotation about +Y, radians) that turns a model's front (-Z, Godot's forward) toward
    /// <paramref name="facing"/>, given as (x, z) on the plane.
    /// </summary>
    public static float YawFor(Vector2 facing) => Mathf.Atan2(-facing.X, -facing.Y);
}
