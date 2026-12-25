using System.Numerics;
using Game.Domain.Combat.Enemies;
using static Game.Domain.Tests.Combat.Enemies.EnemyTestData;

namespace Game.Domain.Tests.Combat.Enemies;

public class EnemyBrainTests
{
    private const float Frame = 1f / 64f;
    private static readonly Vector2 Origin = Vector2.Zero;
    private float _stamina = 100;

    private EnemyBrain Brain(float attackCost = 0) =>
        new(Enemy(attackCost), cost =>
        {
            if (_stamina < cost)
            {
                return false;
            }

            _stamina -= cost;
            return true;
        });

    [Fact]
    public void It_ignores_a_target_out_of_notice_range_and_stands_still()
    {
        var brain = Brain();

        brain.Step(Frame, Origin, new Vector2(NoticeRange + 1, 0));

        Assert.Equal(EnemyState.Idle, brain.State);
        Assert.Equal(Vector2.Zero, brain.MoveDirection);
    }

    [Fact]
    public void It_notices_a_target_in_range_and_moves_toward_it()
    {
        var brain = Brain();

        brain.Step(Frame, Origin, new Vector2(0, 5));

        Assert.Equal(EnemyState.Approach, brain.State);
        Assert.Equal(Vector2.UnitY, brain.MoveDirection);
        Assert.Equal(Vector2.UnitY, brain.Facing);
    }

    [Fact]
    public void Once_noticed_it_keeps_chasing_beyond_notice_range()
    {
        var brain = Brain();
        brain.Step(Frame, Origin, new Vector2(5, 0));

        brain.Step(Frame, Origin, new Vector2(NoticeRange * 3, 0));

        Assert.Equal(EnemyState.Approach, brain.State);
        Assert.Equal(Vector2.UnitX, brain.MoveDirection);
    }

    [Fact]
    public void In_attack_range_it_winds_up_standing_still_then_hits_recovers_and_attacks_again()
    {
        var brain = Brain();
        var target = new Vector2(AttackRange - 0.5f, 0);
        brain.Step(Frame, Origin, target);
        brain.Step(Frame, Origin, target);

        Assert.Equal(EnemyState.Windup, brain.State);
        Assert.True(brain.IsTelegraphing);
        Assert.Equal(Vector2.Zero, brain.MoveDirection);
        Assert.Equal(1, brain.SwingNumber);

        Run(brain, 0.125f, target);
        Assert.True(brain.IsHitboxActive);
        Run(brain, 0.125f, target);
        Assert.Equal(EnemyState.Recovery, brain.State);
        Run(brain, 0.25f, target);

        // Still in range after recovering: it attacks again.
        Assert.Equal(2, brain.SwingNumber);
    }

    [Fact]
    public void The_attack_keeps_the_facing_it_started_with()
    {
        var brain = Brain();
        brain.Step(Frame, Origin, new Vector2(1, 0));
        brain.Step(Frame, Origin, new Vector2(1, 0));

        brain.Step(Frame, Origin, new Vector2(0, 1));

        Assert.Equal(EnemyState.Windup, brain.State);
        Assert.Equal(Vector2.UnitX, brain.Facing);
    }

    [Fact]
    public void Without_stamina_it_waits_in_range_instead_of_attacking()
    {
        _stamina = 5;
        var brain = Brain(attackCost: 10);
        var target = new Vector2(1, 0);
        brain.Step(Frame, Origin, target);
        brain.Step(Frame, Origin, target);

        Assert.Equal(EnemyState.Approach, brain.State);
        Assert.Equal(Vector2.Zero, brain.MoveDirection);
        Assert.Equal(0, brain.SwingNumber);
    }

    [Fact]
    public void When_the_target_is_gone_it_goes_idle_after_its_attack()
    {
        var brain = Brain();
        brain.Step(Frame, Origin, new Vector2(1, 0));
        brain.Step(Frame, Origin, new Vector2(1, 0));

        Run(brain, 0.5f, null);

        Assert.Equal(EnemyState.Idle, brain.State);
        brain.Step(Frame, Origin, null);
        Assert.Equal(EnemyState.Idle, brain.State);
    }

    [Fact]
    public void A_long_frame_still_shows_the_active_phase_for_one_tick()
    {
        var brain = Brain();
        brain.Step(Frame, Origin, new Vector2(1, 0));
        brain.Step(Frame, Origin, new Vector2(1, 0));

        brain.Step(0.2f, Origin, new Vector2(1, 0));
        Assert.True(brain.IsHitboxActive);

        brain.Step(0.1f, Origin, new Vector2(1, 0));
        Assert.Equal(EnemyState.Recovery, brain.State);
    }

    [Theory]
    [InlineData(-1f)]
    [InlineData(float.PositiveInfinity)]
    public void A_bad_delta_throws(float delta)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Brain().Step(delta, Origin, null));
    }

    private static void Run(EnemyBrain brain, float seconds, Vector2? target)
    {
        for (var t = 0f; t < seconds; t += Frame)
        {
            brain.Step(Frame, Origin, target);
        }
    }
}
