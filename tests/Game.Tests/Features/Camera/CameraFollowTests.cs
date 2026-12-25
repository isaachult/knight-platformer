using System.Collections.Generic;
using Game.Features.Camera;
using Godot;

namespace Game.Tests.Features.Camera;

public class CameraFollowTests
{
    private const float Tolerance = 1e-4f;

    [Fact]
    public void One_half_life_closes_half_the_gap()
    {
        Assert.Equal(0.5f, CameraRigMath.SmoothingFactor(0.1f, 0.1f), Tolerance);
        Assert.Equal(0.75f, CameraRigMath.SmoothingFactor(0.1f, 0.2f), Tolerance);
    }

    [Fact]
    public void Smoothing_does_not_depend_on_the_frame_rate()
    {
        var at60 = Vector3.Zero;
        for (var i = 0; i < 60; i++)
        {
            at60 = CameraRigMath.Follow(at60, new Vector3(10f, 0f, 0f), 0.25f, 1f / 60f);
        }

        var at144 = Vector3.Zero;
        for (var i = 0; i < 144; i++)
        {
            at144 = CameraRigMath.Follow(at144, new Vector3(10f, 0f, 0f), 0.25f, 1f / 144f);
        }

        // One second is four half-lives: 15/16 of the way.
        Assert.Equal(10f * 15f / 16f, at60.X, 1e-3f);
        Assert.Equal(at60.X, at144.X, 1e-3f);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    public void A_half_life_of_zero_or_less_snaps(float halfLife)
    {
        Assert.Equal(1f, CameraRigMath.SmoothingFactor(halfLife, 1f / 60f));
        Assert.Equal(new Vector2(3f, 4f), CameraRigMath.Follow(Vector2.Zero, new Vector2(3f, 4f), halfLife, 1f / 60f));
    }

    [Fact]
    public void No_time_means_no_movement()
    {
        Assert.Equal(0f, CameraRigMath.SmoothingFactor(0.1f, 0f));
    }

    [Fact]
    public void ValidateMotion_accepts_typical_values_and_rejects_negative_or_non_finite_ones()
    {
        var problems = new List<string>();
        CameraRigMath.ValidateMotion(0.1f, 1.5f, 0.25f, 0.4f, 1.5f, 15f, problems);
        Assert.Empty(problems);

        CameraRigMath.ValidateMotion(-0.1f, float.NaN, 0f, 0f, float.PositiveInfinity, 0f, problems);
        Assert.Equal(3, problems.Count);
        Assert.Contains("follow half-life", problems[0], System.StringComparison.Ordinal);
    }

    private static readonly Vector2 Screen = new(1280f, 720f);

    [Fact]
    public void A_cursor_at_the_centre_gives_no_lean()
    {
        Assert.Equal(Vector2.Zero, CameraRigMath.CursorLean(Screen / 2f, Screen));
    }

    [Fact]
    public void The_cursor_lean_follows_the_screen_offset_with_down_as_positive_z()
    {
        // Halfway to the bottom edge: half a lean toward +z (down the screen).
        var lean = CameraRigMath.CursorLean(new Vector2(640f, 540f), Screen);

        Assert.Equal(0f, lean.X, Tolerance);
        Assert.Equal(0.5f, lean.Y, Tolerance);
    }

    [Fact]
    public void The_cursor_lean_is_capped_at_length_one()
    {
        var lean = CameraRigMath.CursorLean(new Vector2(1280f, 0f), Screen);

        Assert.Equal(1f, lean.Length(), Tolerance);
        Assert.True(lean.X > 0f && lean.Y < 0f);
    }

    [Theory]
    [InlineData(0f, 0f, float.NaN, 0f)]
    [InlineData(0f, 720f, 10f, 10f)]
    [InlineData(1280f, 0f, 10f, 10f)]
    public void The_cursor_lean_is_zero_for_an_empty_viewport_or_a_bad_position(float width, float height, float x, float y)
    {
        Assert.Equal(Vector2.Zero, CameraRigMath.CursorLean(new Vector2(x, y), new Vector2(width, height)));
    }
}
