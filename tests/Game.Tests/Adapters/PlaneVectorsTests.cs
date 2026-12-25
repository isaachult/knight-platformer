using Game.Adapters;
using Godot;

namespace Game.Tests.Adapters;

public class PlaneVectorsTests
{
    [Fact]
    public void ToGodot_puts_domain_y_on_godot_z_at_ground_height()
    {
        var result = new System.Numerics.Vector2(3f, -4f).ToGodot();

        Assert.Equal(new Vector3(3f, 0f, -4f), result);
    }

    [Fact]
    public void ToNumerics_drops_height()
    {
        var result = new Vector3(3f, 9f, -4f).ToNumerics();

        Assert.Equal(new System.Numerics.Vector2(3f, -4f), result);
    }

    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(1.5f, -2.5f)]
    [InlineData(-100f, 42f)]
    public void Round_trip_keeps_plane_values(float x, float y)
    {
        var original = new System.Numerics.Vector2(x, y);

        Assert.Equal(original, original.ToGodot().ToNumerics());
    }

    [Fact]
    public void ToPlane_drops_height_and_FromPlane_puts_it_on_the_ground()
    {
        Assert.Equal(new Vector2(3f, -4f), new Vector3(3f, 9f, -4f).ToPlane());
        Assert.Equal(new Vector3(3f, 0f, -4f), new Vector2(3f, -4f).FromPlane());
    }

    [Fact]
    public void A_godot_plane_vector_and_a_domain_vector_convert_both_ways()
    {
        Assert.Equal(new System.Numerics.Vector2(3f, -4f), new Vector2(3f, -4f).ToNumerics());
        Assert.Equal(new Vector2(3f, -4f), new Vector2(3f, -4f).ToNumerics().ToPlane());
    }
}
