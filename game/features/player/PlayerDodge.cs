using Godot;

namespace Game.Features.Player;

/// <summary>Engine-free dodge math on the ground plane.</summary>
public static class PlayerDodge
{
    /// <summary>
    /// Which way a dodge goes: the movement input's direction if there is any, else the facing. Always a unit
    /// vector, so the dodge covers its full distance even with a half-pushed stick.
    /// </summary>
    public static Vector2 Direction(Vector2 moveInput, Vector2 facing)
    {
        if (float.IsFinite(moveInput.X) && float.IsFinite(moveInput.Y) && moveInput.LengthSquared() > 0f)
        {
            return moveInput.Normalized();
        }

        return facing.LengthSquared() > 0f ? facing.Normalized() : PlayerFacing.Initial;
    }

    /// <summary>The constant speed that covers <paramref name="distance"/> in <paramref name="duration"/>; 0 if either isn't positive.</summary>
    public static float Speed(float distance, float duration) =>
        distance > 0f && duration > 0f ? distance / duration : 0f;
}
