using System;
using System.Collections.Generic;
using System.Globalization;
using Game.Features.Camera;
using Godot;

namespace Game.Tests.Features.Camera;

public class CameraRigMathTests
{
    private const Camera3D.ProjectionType Perspective = Camera3D.ProjectionType.Perspective;

    [Theory]
    [InlineData(10f, 5f)]
    [InlineData(55f, 18f)]
    [InlineData(89f, 0.5f)]
    public void Offset_length_equals_distance(float pitch, float distance)
    {
        Assert.Equal(distance, CameraRigMath.OffsetFor(pitch, distance).Length(), 1e-3f);
    }

    [Fact]
    public void Offset_at_45_degrees_has_equal_height_and_depth()
    {
        var offset = CameraRigMath.OffsetFor(45f, 10f);

        Assert.Equal(offset.Y, offset.Z, 1e-4f);
    }

    [Fact]
    public void Offset_points_up_and_toward_positive_z()
    {
        var offset = CameraRigMath.OffsetFor(55f, 18f);

        Assert.Equal(0f, offset.X);
        Assert.True(offset.Y > 0f);
        Assert.True(offset.Z > 0f);
    }

    [Fact]
    public void Validate_accepts_typical_values()
    {
        var problems = new List<string>();

        CameraRigMath.Validate(Perspective, 55f, 18f, 30f, 14f, problems);
        CameraRigMath.Validate(Camera3D.ProjectionType.Orthogonal, 55f, 18f, 0f, 14f, problems);

        Assert.Empty(problems);
    }

    [Fact]
    public void Validate_rejects_frustum_projection()
    {
        var problems = new List<string>();

        CameraRigMath.Validate(Camera3D.ProjectionType.Frustum, 55f, 18f, 30f, 14f, problems);

        Assert.NotEmpty(problems);
    }

    [Theory]
    [InlineData(9f, 18f, 30f, 14f)]
    [InlineData(90f, 18f, 30f, 14f)]
    [InlineData(55f, 0f, 30f, 14f)]
    [InlineData(55f, -1f, 30f, 14f)]
    [InlineData(55f, 18f, 0f, 14f)]
    [InlineData(55f, 18f, 180f, 14f)]
    [InlineData(float.NaN, 18f, 30f, 14f)]
    [InlineData(55f, float.PositiveInfinity, 30f, 14f)]
    [InlineData(55f, float.NaN, 30f, 14f)]
    public void Validate_rejects_out_of_range_perspective_values(float pitch, float distance, float fov, float size)
    {
        var problems = new List<string>();

        CameraRigMath.Validate(Perspective, pitch, distance, fov, size, problems);

        Assert.NotEmpty(problems);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void Validate_rejects_unusable_orthographic_size(float size)
    {
        var problems = new List<string>();

        CameraRigMath.Validate(Camera3D.ProjectionType.Orthogonal, 55f, 18f, 30f, size, problems);

        Assert.Single(problems);
    }

    [Fact]
    public void Messages_are_invariant_under_sv_SE()
    {
        Assert.Equal("sv-SE", CultureInfo.CurrentCulture.Name);
        var problems = new List<string>();

        CameraRigMath.Validate(Perspective, 5.5f, 18f, 30f, 14f, problems);

        Assert.Contains("5.5", problems[0], StringComparison.Ordinal);
    }
}
