using Game.Features.Input;
using Godot;

namespace Game.Tests.Features.Input;

public class AimAssistTests
{
    private static readonly AimAssistSettings On = new(true, ConeDegrees: 20f, Range: 10f, Strength: 0.5f);

    [Fact]
    public void A_target_inside_the_cone_bends_the_aim_by_the_strength()
    {
        var assist = new AimAssist(Vector2.Right, Vector2.Zero, On);
        var target = Vector2.Right.Rotated(Mathf.DegToRad(10f)) * 5f;

        assist.Consider(target);

        Assert.Equal(5f, Mathf.RadToDeg(Vector2.Right.AngleTo(assist.Result())), 3);
    }

    [Fact]
    public void Targets_outside_the_cone_or_range_or_on_top_do_nothing()
    {
        var assist = new AimAssist(Vector2.Right, Vector2.Zero, On);

        assist.Consider(Vector2.Right.Rotated(Mathf.DegToRad(30f)) * 5f);
        assist.Consider(Vector2.Right * 11f);
        assist.Consider(Vector2.Zero);

        Assert.Equal(Vector2.Right, assist.Result());
    }

    [Fact]
    public void The_target_closest_in_angle_wins()
    {
        var assist = new AimAssist(Vector2.Right, Vector2.Zero, On with { Strength = 1f });
        var near = Vector2.Right.Rotated(Mathf.DegToRad(-4f)) * 8f;

        assist.Consider(Vector2.Right.Rotated(Mathf.DegToRad(15f)) * 2f);
        assist.Consider(near);

        Assert.True(assist.Result().IsEqualApprox(near.Normalized()));
    }

    [Fact]
    public void Turned_off_it_leaves_the_aim_alone()
    {
        var assist = new AimAssist(Vector2.Right, Vector2.Zero, On with { Enabled = false });

        assist.Consider(Vector2.Right.Rotated(0.1f) * 3f);

        Assert.Equal(Vector2.Right, assist.Result());
        Assert.Equal(Vector2.Right, new AimAssist(Vector2.Right, Vector2.Zero, AimAssistSettings.Off).Result());
    }

    [Fact]
    public void It_applies_only_on_the_controller_with_direction_input()
    {
        Assert.True(AimAssist.Applies(InputDevice.Controller, On, Vector2.Right, Vector2.Zero));
        Assert.True(AimAssist.Applies(InputDevice.Controller, On, Vector2.Zero, Vector2.Up));
        Assert.False(AimAssist.Applies(InputDevice.Controller, On, Vector2.Zero, Vector2.Zero));
        Assert.False(AimAssist.Applies(InputDevice.KeyboardMouse, On, Vector2.Right, Vector2.Zero));
        Assert.False(AimAssist.Applies(InputDevice.Controller, On with { Enabled = false }, Vector2.Right, Vector2.Zero));
    }

    [Fact]
    public void Strength_zero_leaves_the_aim_alone()
    {
        var assist = new AimAssist(Vector2.Right, Vector2.Zero, On with { Strength = 0f });

        assist.Consider(Vector2.Right.Rotated(0.1f) * 3f);

        Assert.Equal(Vector2.Right, assist.Result());
    }

    [Theory]
    [InlineData(20f, 10f, 0.5f, true)]
    [InlineData(-1f, 10f, 0.5f, false)]
    [InlineData(100f, 10f, 0.5f, false)]
    [InlineData(20f, float.NaN, 0.5f, false)]
    [InlineData(20f, 10f, 1.5f, false)]
    public void Settings_are_checked(float cone, float range, float strength, bool valid)
    {
        Assert.Equal(valid, new AimAssistSettings(true, cone, range, strength).IsValid);
    }
}
