using System.Numerics;
using Game.Domain.Combat.Enemies;
using Game.Domain.Content;
using static Game.Domain.Tests.Combat.Enemies.EnemyTestData;

namespace Game.Domain.Tests.Combat.Enemies;

public class EnemyBehaviourTests
{
    private const float Frame = 1f / 64f;
    private static readonly Vector2 Origin = Vector2.Zero;

    private static EnemyBrain Brain(EnemyDefinition enemy) => new(enemy, _ => true);

    private static void Run(EnemyBrain brain, float seconds, Vector2 position, Vector2? target, LurePull? lure = null)
    {
        for (var t = 0f; t < seconds - (Frame / 2); t += Frame)
        {
            brain.Step(Frame, position, target, lure);
        }
    }

    [Fact]
    public void A_ranged_enemy_closes_in_to_attack_range_then_attacks()
    {
        var brain = Brain(Ranged());

        brain.Step(Frame, Origin, new Vector2(RangedAttackRange + 0.5f, 0));
        Assert.Equal(EnemyState.Approach, brain.State);
        Assert.Equal(Vector2.UnitX, brain.MoveDirection);

        brain.Step(Frame, Origin, new Vector2(RangedAttackRange - 0.5f, 0));
        Assert.Equal(EnemyState.Windup, brain.State);
    }

    [Fact]
    public void A_ranged_enemy_backs_away_from_a_target_too_close_still_facing_it()
    {
        var brain = Brain(Ranged());

        brain.Step(Frame, Origin, new Vector2(KeepDistance - 1, 0));

        Assert.Equal(EnemyState.Approach, brain.State);
        Assert.Equal(-Vector2.UnitX, brain.MoveDirection);
        Assert.Equal(Vector2.UnitX, brain.Facing);
    }

    [Fact]
    public void A_ranged_enemy_between_keep_distance_and_range_holds_and_shoots()
    {
        var brain = Brain(Ranged());

        brain.Step(Frame, Origin, new Vector2((KeepDistance + RangedAttackRange) / 2, 0));

        Assert.Equal(EnemyState.Windup, brain.State);
        Assert.Equal(Vector2.Zero, brain.MoveDirection);
    }

    [Fact]
    public void A_pounce_leaps_along_its_facing_only_during_the_active_phase()
    {
        var brain = Brain(Pouncer());
        var target = new Vector2(0, 3.5f);

        brain.Step(Frame, Origin, target);
        Assert.Equal(EnemyState.Windup, brain.State);
        Assert.Equal(0f, brain.LeapSpeed);

        Run(brain, 0.125f, Origin, target);
        Assert.Equal(EnemyState.Active, brain.State);
        Assert.Equal(LeapDistance / 0.125f, brain.LeapSpeed, 3);
        Assert.Equal(Vector2.UnitY, brain.Facing);

        Run(brain, 0.125f, Origin, target);
        Assert.Equal(EnemyState.Recovery, brain.State);
        Assert.Equal(0f, brain.LeapSpeed);
    }

    [Fact]
    public void A_melee_enemy_never_leaps()
    {
        var brain = Brain(Enemy());
        brain.Step(Frame, Origin, new Vector2(0, 1));
        Run(brain, 0.125f, Origin, new Vector2(0, 1));

        Assert.Equal(EnemyState.Active, brain.State);
        Assert.Equal(0f, brain.LeapSpeed);
    }

    [Fact]
    public void A_lure_pull_makes_it_follow_the_point_and_ignore_the_target()
    {
        var brain = Brain(Enemy());
        var lure = new LurePull(new Vector2(-5, 0), 0.5f);

        brain.Step(Frame, Origin, new Vector2(0, 1), lure);

        Assert.Equal(EnemyState.Lured, brain.State);
        Assert.Equal(-Vector2.UnitX, brain.MoveDirection);
        Assert.Equal(-Vector2.UnitX, brain.Facing);
        Assert.Equal(0, brain.SwingNumber);
    }

    [Fact]
    public void Lured_it_stops_at_the_point()
    {
        var brain = Brain(Enemy());

        brain.Step(Frame, new Vector2(-5, 0.05f), null, new LurePull(new Vector2(-5, 0), 0.5f));

        Assert.Equal(EnemyState.Lured, brain.State);
        Assert.Equal(Vector2.Zero, brain.MoveDirection);
    }

    [Fact]
    public void A_committed_attack_finishes_before_the_lure_takes_over()
    {
        var brain = Brain(Enemy());
        var target = new Vector2(0, 1);
        var lure = new LurePull(new Vector2(-5, 0), 0.5f);
        brain.Step(Frame, Origin, target);
        Assert.Equal(EnemyState.Windup, brain.State);

        brain.Step(Frame, Origin, target, lure);
        Assert.Equal(EnemyState.Windup, brain.State);

        Run(brain, 0.5f, Origin, target, lure);
        Assert.Equal(EnemyState.Lured, brain.State);
    }

    [Fact]
    public void When_the_pull_stops_it_is_distracted_then_idle_then_notices_again()
    {
        var brain = Brain(Enemy());
        var target = new Vector2(0, 5);
        brain.Step(Frame, Origin, target, new LurePull(new Vector2(-5, 0), 0.25f));

        brain.Step(Frame, Origin, target);
        Assert.Equal(EnemyState.Distracted, brain.State);
        Assert.Equal(Vector2.Zero, brain.MoveDirection);

        // The frame the pull stopped already counted toward the distraction.
        Run(brain, 0.25f - Frame, Origin, target);
        Assert.Equal(EnemyState.Idle, brain.State);

        brain.Step(Frame, Origin, target);
        Assert.Equal(EnemyState.Approach, brain.State);
    }

    [Fact]
    public void A_new_pull_during_the_distraction_lures_it_again()
    {
        var brain = Brain(Enemy());
        var lure = new LurePull(new Vector2(-5, 0), 1f);
        brain.Step(Frame, Origin, null, lure);
        brain.Step(Frame, Origin, null);
        Assert.Equal(EnemyState.Distracted, brain.State);

        brain.Step(Frame, Origin, null, lure);

        Assert.Equal(EnemyState.Lured, brain.State);
    }

    [Fact]
    public void Tags_are_sorted_and_asked_for_by_exact_name()
    {
        var pouncer = Pouncer();

        Assert.True(pouncer.HasTag("cat"));
        Assert.False(pouncer.HasTag("Cat"));
        Assert.False(Enemy().HasTag("cat"));
        Assert.Empty(Enemy().Tags);
    }

    [Fact]
    public void A_ranged_enemy_against_a_wall_attacks_from_inside_its_keep_distance()
    {
        var brain = Brain(Ranged());

        brain.Step(Frame, Origin, new Vector2(KeepDistance - 1, 0), null, blocked: true);

        Assert.Equal(EnemyState.Windup, brain.State);
    }

    [Theory]
    [InlineData(float.NaN, 0f, 0.5f)]
    [InlineData(float.PositiveInfinity, 0f, 0.5f)]
    [InlineData(0f, 0f, float.NaN)]
    [InlineData(0f, 0f, float.PositiveInfinity)]
    public void A_lure_pull_with_numbers_that_are_not_finite_is_refused(float x, float y, float distract)
    {
        var brain = Brain(Enemy());

        Assert.Throws<ArgumentOutOfRangeException>(() => brain.Step(Frame, Origin, null, new LurePull(new Vector2(x, y), distract)));
    }

    [Fact]
    public void A_ranged_enemy_shoots_once_each_time_its_attack_goes_active_along_the_locked_facing()
    {
        var brain = Brain(Ranged());
        var target = new Vector2(0, (KeepDistance + RangedAttackRange) / 2);

        brain.Step(Frame, Origin, target);
        Assert.Equal(EnemyState.Windup, brain.State);
        Assert.Equal(0, brain.ShotNumber);

        // The target sidesteps during the wind-up: the shot still goes where the wind-up faced.
        Run(brain, 0.125f, Origin, new Vector2(3, 0));
        Assert.Equal(EnemyState.Active, brain.State);
        Assert.Equal(1, brain.ShotNumber);
        Assert.Equal(Vector2.UnitY, brain.Facing);

        Run(brain, 0.125f, Origin, target);
        Assert.Equal(1, brain.ShotNumber);
    }

    [Fact]
    public void Melee_and_pounce_enemies_never_shoot()
    {
        var melee = Brain(Enemy());
        var pouncer = Brain(Pouncer());
        for (var i = 0; i < 64; i++)
        {
            melee.Step(Frame, Origin, new Vector2(0, 1));
            pouncer.Step(Frame, Origin, new Vector2(0, 3.5f));
        }

        Assert.True(melee.SwingNumber > 0 && pouncer.SwingNumber > 0);
        Assert.Equal(0, melee.ShotNumber);
        Assert.Equal(0, pouncer.ShotNumber);
    }
}
