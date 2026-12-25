using Game.Features.Player;
using Godot;

namespace Game.Tests.Features.Player;

public class PlayerMotionTests
{
    private const float MaxSpeed = 5f;
    private const float Acceleration = 40f;
    private const float Deceleration = 60f;
    private const float Dt = 1f / 60f;
    private const float Tolerance = 1e-4f;

    private static Vector2 Step(Vector2 velocity, Vector2 input) =>
        PlayerMotion.Step(velocity, input, MaxSpeed, Acceleration, Deceleration, Dt);

    [Fact]
    public void Input_speeds_up_by_acceleration_per_step()
    {
        var velocity = Step(Vector2.Zero, Vector2.Right);

        Assert.Equal(Acceleration * Dt, velocity.X, Tolerance);
        Assert.Equal(0f, velocity.Y);
    }

    [Fact]
    public void Speed_levels_off_at_the_top_speed()
    {
        var velocity = Vector2.Zero;
        for (var i = 0; i < 120; i++)
        {
            velocity = Step(velocity, Vector2.Right);
        }

        Assert.Equal(MaxSpeed, velocity.Length(), Tolerance);
    }

    [Fact]
    public void Diagonal_movement_is_no_faster_than_straight()
    {
        var diagonal = new Vector2(1f, 1f);
        var velocity = Vector2.Zero;
        for (var i = 0; i < 120; i++)
        {
            velocity = Step(velocity, diagonal);
        }

        Assert.Equal(MaxSpeed, velocity.Length(), Tolerance);
    }

    [Fact]
    public void A_half_pushed_stick_gives_half_speed()
    {
        var velocity = Vector2.Zero;
        for (var i = 0; i < 120; i++)
        {
            velocity = Step(velocity, new Vector2(0f, 0.5f));
        }

        Assert.Equal(MaxSpeed / 2f, velocity.Y, Tolerance);
    }

    [Fact]
    public void Without_input_speed_drops_by_deceleration_and_stops_at_zero()
    {
        var velocity = Step(new Vector2(MaxSpeed, 0f), Vector2.Zero);
        Assert.Equal(MaxSpeed - (Deceleration * Dt), velocity.X, Tolerance);

        for (var i = 0; i < 10; i++)
        {
            velocity = Step(velocity, Vector2.Zero);
        }

        Assert.Equal(Vector2.Zero, velocity);
    }

    [Fact]
    public void Turning_around_moves_the_velocity_toward_the_new_direction()
    {
        var velocity = Step(new Vector2(MaxSpeed, 0f), Vector2.Left);

        Assert.Equal(MaxSpeed - (Acceleration * Dt), velocity.X, Tolerance);
    }

    [Theory]
    [InlineData(float.NaN, 0f)]
    [InlineData(float.PositiveInfinity, 1f)]
    public void Input_that_is_not_finite_counts_as_none(float x, float y)
    {
        var velocity = Step(new Vector2(MaxSpeed, 0f), new Vector2(x, y));

        Assert.Equal(MaxSpeed - (Deceleration * Dt), velocity.X, Tolerance);
    }
}
