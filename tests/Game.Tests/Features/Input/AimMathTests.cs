using Game.Features.Input;
using Godot;

namespace Game.Tests.Features.Input;

public class AimMathTests
{
    [Fact]
    public void Ray_straight_down_hits_below_the_origin()
    {
        Assert.True(AimMath.TryGroundPoint(new Vector3(2f, 5f, -3f), new Vector3(0f, -1f, 0f), out var point));
        Assert.Equal(new Vector3(2f, 0f, -3f), point);
    }

    [Fact]
    public void Angled_ray_hits_along_its_direction()
    {
        Assert.True(AimMath.TryGroundPoint(new Vector3(0f, 4f, 0f), new Vector3(1f, -1f, 2f), out var point));
        Assert.Equal(0f, point.Y);
        Assert.Equal(4f, point.X, 1e-4f);
        Assert.Equal(8f, point.Z, 1e-4f);
    }

    [Fact]
    public void Ray_parallel_to_the_ground_misses()
    {
        Assert.False(AimMath.TryGroundPoint(new Vector3(0f, 4f, 0f), new Vector3(1f, 0f, 0f), out _));
    }

    [Fact]
    public void Ray_pointing_up_from_above_misses()
    {
        Assert.False(AimMath.TryGroundPoint(new Vector3(0f, 4f, 0f), new Vector3(0f, 1f, 1f), out _));
    }

    [Fact]
    public void Ray_from_below_the_plane_pointing_down_misses()
    {
        Assert.False(AimMath.TryGroundPoint(new Vector3(0f, -1f, 0f), new Vector3(0f, -1f, 0f), out _));
    }

    [Fact]
    public void Ray_from_below_the_plane_pointing_up_hits()
    {
        Assert.True(AimMath.TryGroundPoint(new Vector3(0f, -2f, 0f), new Vector3(0f, 1f, 0f), out var point));
        Assert.Equal(Vector3.Zero, point);
    }

    [Fact]
    public void Zero_or_non_finite_input_misses()
    {
        Assert.False(AimMath.TryGroundPoint(new Vector3(0f, 4f, 0f), Vector3.Zero, out _));
        Assert.False(AimMath.TryGroundPoint(new Vector3(float.NaN, 4f, 0f), new Vector3(0f, -1f, 0f), out _));
        Assert.False(AimMath.TryGroundPoint(new Vector3(0f, 4f, 0f), new Vector3(0f, float.NaN, 0f), out _));
        Assert.False(AimMath.TryGroundPoint(new Vector3(0f, 4f, 0f), new Vector3(0f, float.NegativeInfinity, 0f), out _));
    }

    [Fact]
    public void Tiny_non_normalised_45_degree_ray_hits()
    {
        Assert.True(AimMath.TryGroundPoint(new Vector3(0f, 2f, 0f), new Vector3(1e-8f, -1e-8f, 0f), out var point));
        Assert.Equal(2f, point.X, 1e-4f);
    }

    [Fact]
    public void Huge_near_parallel_ray_misses_instead_of_overflowing()
    {
        Assert.False(AimMath.TryGroundPoint(new Vector3(0f, 1e30f, 0f), new Vector3(1e30f, -1e20f, 0f), out _));
    }

    [Fact]
    public void Stick_inside_the_deadzone_has_no_direction()
    {
        Assert.False(AimMath.TryStickDirection(new Vector2(0.1f, 0.1f), 0.2f, out _));
        Assert.False(AimMath.TryStickDirection(Vector2.Zero, 0f, out _));
    }

    [Fact]
    public void Stick_exactly_on_the_deadzone_counts()
    {
        Assert.True(AimMath.TryStickDirection(new Vector2(0.25f, 0f), 0.25f, out var direction));
        Assert.Equal(new Vector2(1f, 0f), direction);
    }

    [Fact]
    public void Stick_outside_the_deadzone_is_normalized()
    {
        Assert.True(AimMath.TryStickDirection(new Vector2(0f, -0.5f), 0.2f, out var direction));
        Assert.Equal(new Vector2(0f, -1f), direction);
    }

    [Fact]
    public void Diagonal_stick_is_unit_length()
    {
        Assert.True(AimMath.TryStickDirection(new Vector2(1f, 1f), 0.2f, out var direction));
        Assert.Equal(1f, direction.Length(), 1e-5f);
    }

    [Fact]
    public void Non_finite_stick_has_no_direction()
    {
        Assert.False(AimMath.TryStickDirection(new Vector2(float.NaN, 1f), 0.2f, out _));
    }
}
