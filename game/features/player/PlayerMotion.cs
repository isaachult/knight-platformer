using Godot;

namespace Game.Features.Player;

/// <summary>
/// Engine-free movement math on the ground plane: velocity eases toward the input's direction and speed.
/// Allocation-free; called every physics frame.
/// </summary>
public static class PlayerMotion
{
    /// <summary>
    /// One physics step of velocity. With input, velocity moves toward <c>input × maxSpeed</c> by at most
    /// <c>acceleration × dt</c> (a stick pushed halfway gives half speed; input longer than 1 counts as 1).
    /// Without input it slows toward zero by at most <c>deceleration × dt</c>. Non-finite input counts as none.
    /// Above the target speed with input held (say, after a speed debuff), it slows at the acceleration rate:
    /// any change of velocity under the player's control uses acceleration.
    /// </summary>
    /// <param name="velocity">Current plane velocity (m/s).</param>
    /// <param name="input">Movement input, length 0 to 1 (keyboard gives 8 directions, a stick any).</param>
    /// <param name="maxSpeed">Top speed (m/s).</param>
    /// <param name="acceleration">Speed-up rate (m/s²).</param>
    /// <param name="deceleration">Slow-down rate with no input (m/s²).</param>
    /// <param name="deltaSeconds">The physics step.</param>
    public static Vector2 Step(Vector2 velocity, Vector2 input, float maxSpeed, float acceleration, float deceleration, float deltaSeconds)
    {
        if (!float.IsFinite(input.X) || !float.IsFinite(input.Y))
        {
            input = Vector2.Zero;
        }

        var length = input.Length();
        if (length > 1f)
        {
            input /= length;
        }

        return input == Vector2.Zero
            ? velocity.MoveToward(Vector2.Zero, deceleration * deltaSeconds)
            : velocity.MoveToward(input * maxSpeed, acceleration * deltaSeconds);
    }
}
