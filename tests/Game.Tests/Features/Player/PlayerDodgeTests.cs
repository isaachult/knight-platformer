using Game.Features.Player;
using Godot;

namespace Game.Tests.Features.Player;

public class PlayerDodgeTests
{
    private const float Tolerance = 1e-5f;

    [Fact]
    public void The_dodge_goes_where_the_player_moves_at_full_length()
    {
        var direction = PlayerDodge.Direction(new Vector2(0.3f, 0.4f), Vector2.Left);

        Assert.Equal(0.6f, direction.X, Tolerance);
        Assert.Equal(0.8f, direction.Y, Tolerance);
    }

    [Fact]
    public void Without_movement_the_dodge_goes_where_the_player_faces()
    {
        Assert.Equal(Vector2.Left, PlayerDodge.Direction(Vector2.Zero, Vector2.Left));
        Assert.Equal(Vector2.Left, PlayerDodge.Direction(new Vector2(float.NaN, 0f), Vector2.Left));
    }

    [Fact]
    public void Without_movement_or_facing_the_dodge_uses_the_initial_facing()
    {
        Assert.Equal(PlayerFacing.Initial, PlayerDodge.Direction(Vector2.Zero, Vector2.Zero));
    }

    [Theory]
    [InlineData(3.5f, 0.35f, 10f)]
    [InlineData(0f, 0.35f, 0f)]
    [InlineData(3.5f, 0f, 0f)]
    [InlineData(-1f, 0.35f, 0f)]
    public void The_speed_covers_the_distance_in_the_duration(float distance, float duration, float expected)
    {
        Assert.Equal(expected, PlayerDodge.Speed(distance, duration), Tolerance);
    }
}
