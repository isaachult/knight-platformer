using Game.Features.Input;
using Game.Features.Player;
using Godot;

namespace Game.Tests.Features.Player;

public class PlayerFacingTests
{
    private const float Tolerance = 1e-5f;
    private static readonly Vector2 Previous = new(0f, 1f);
    private static readonly Vector2 Position = new(2f, 3f);

    [Fact]
    public void With_the_mouse_the_player_faces_the_cursor()
    {
        var facing = PlayerFacing.Resolve(InputDevice.KeyboardMouse, true, new Vector2(6f, 6f), Position, Vector2.Zero, Vector2.Zero, Previous);

        Assert.Equal(new Vector2(0.8f, 0.6f), facing);
    }

    [Fact]
    public void A_cursor_off_the_ground_or_on_the_player_keeps_the_facing()
    {
        Assert.Equal(Previous, PlayerFacing.Resolve(InputDevice.KeyboardMouse, false, new Vector2(9f, 9f), Position, Vector2.Zero, Vector2.Zero, Previous));
        Assert.Equal(Previous, PlayerFacing.Resolve(InputDevice.KeyboardMouse, true, Position + new Vector2(0.01f, 0f), Position, Vector2.Zero, Vector2.Zero, Previous));
    }

    [Fact]
    public void With_the_mouse_the_stick_and_movement_are_ignored()
    {
        var facing = PlayerFacing.Resolve(InputDevice.KeyboardMouse, false, Vector2.Zero, Position, Vector2.Right, Vector2.Up, Previous);

        Assert.Equal(Previous, facing);
    }

    [Fact]
    public void With_a_controller_the_right_stick_wins_over_movement()
    {
        var facing = PlayerFacing.Resolve(InputDevice.Controller, true, new Vector2(9f, 9f), Position, new Vector2(0f, -0.4f), Vector2.Right, Previous);

        Assert.Equal(new Vector2(0f, -1f), facing);
    }

    [Fact]
    public void With_a_controller_and_no_stick_the_player_faces_where_it_moves_or_keeps_its_facing()
    {
        Assert.Equal(Vector2.Right, PlayerFacing.Resolve(InputDevice.Controller, false, Vector2.Zero, Position, Vector2.Zero, new Vector2(0.5f, 0f), Previous));
        Assert.Equal(Previous, PlayerFacing.Resolve(InputDevice.Controller, false, Vector2.Zero, Position, Vector2.Zero, Vector2.Zero, Previous));
    }

    [Theory]
    [InlineData(0f, -1f)]
    [InlineData(0f, 1f)]
    [InlineData(-1f, 0f)]
    [InlineData(1f, 0f)]
    [InlineData(0.6f, -0.8f)]
    public void The_yaw_turns_the_model_front_toward_the_facing(float x, float y)
    {
        var yaw = PlayerFacing.YawFor(new Vector2(x, y));

        // The model's front is -Z; rotated by the yaw it must point along the facing (x, 0, y).
        var front = new Vector3(0f, 0f, -1f).Rotated(Vector3.Up, yaw);
        Assert.Equal(x, front.X, Tolerance);
        Assert.Equal(y, front.Z, Tolerance);
    }
}
