using Game.Features.Player;

namespace Game.Tests.Features.Player;

public class PlayerPoseTests
{
    private const float Threshold = 0.3f;

    [Theory]
    [InlineData(true, true, true, true, 5f, PlayerPose.Down)]
    [InlineData(false, true, true, true, 5f, PlayerPose.Dodge)]
    [InlineData(false, false, true, true, 5f, PlayerPose.Heal)]
    [InlineData(false, false, false, true, 5f, PlayerPose.Attack)]
    [InlineData(false, false, false, false, 5f, PlayerPose.Run)]
    [InlineData(false, false, false, false, 0.3f, PlayerPose.Idle)]
    [InlineData(false, false, false, false, 0f, PlayerPose.Idle)]
    public void The_first_pose_that_applies_wins(bool dead, bool dodging, bool healing, bool attacking, float speed, PlayerPose expected) =>
        Assert.Equal(expected, PlayerPoses.Choose(dead, dodging, healing, attacking, speed, Threshold));

    [Theory]
    [InlineData(5f, 5f, 0.5f, 1f)]
    [InlineData(4f, 5f, 0.5f, 0.8f)]
    [InlineData(1f, 5f, 0.5f, 0.5f)]
    [InlineData(7f, 5f, 0.5f, 1.4f)]
    [InlineData(3f, 0f, 0.5f, 1f)]
    public void The_run_plays_in_proportion_to_speed_but_not_below_the_minimum(float speed, float full, float minimum, float expected) =>
        Assert.Equal(expected, PlayerPoses.RunSpeedScale(speed, full, minimum), 4);

    [Theory]
    [InlineData(-0.5f, false, true)]
    [InlineData(0.5f, true, false)]
    [InlineData(-0.1f, false, false)]
    [InlineData(0.1f, true, true)]
    [InlineData(0f, true, true)]
    public void Facing_nearly_up_or_down_keeps_the_previous_side(float facingX, bool previous, bool expected) =>
        Assert.Equal(expected, PlayerPoses.FacesLeft(facingX, previous, 0.15f));
}
