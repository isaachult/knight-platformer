using Game.Domain.Combat.Weapons;
using static Game.Domain.Tests.Combat.Weapons.WeaponTestData;

namespace Game.Domain.Tests.Combat.Weapons;

public class AttackSequenceTests
{
    private float _stamina = 100;

    private AttackSequence Sequence(int steps = 3, float comboWindow = 0.25f) =>
        new(Weapon(steps, comboWindow), cost =>
        {
            if (_stamina < cost)
            {
                return false;
            }

            _stamina -= cost;
            return true;
        });

    [Fact]
    public void A_press_while_idle_starts_the_first_step_in_wind_up()
    {
        var attack = Sequence();

        attack.Press(AttackKind.Light);

        Assert.Equal(AttackPhase.Windup, attack.Phase);
        Assert.Equal(0, attack.CurrentStep);
        Assert.Equal(1, attack.SwingNumber);
        Assert.False(attack.IsHitboxActive);
    }

    [Fact]
    public void An_attack_goes_through_wind_up_active_and_recovery_to_idle()
    {
        var attack = Sequence();
        attack.Press(AttackKind.Light);

        Run(attack, 0.125f);
        Assert.Equal(AttackPhase.Active, attack.Phase);
        Assert.True(attack.IsHitboxActive);

        Run(attack, 0.125f);
        Assert.Equal(AttackPhase.Recovery, attack.Phase);
        Assert.True(attack.CanCancel);

        Run(attack, 0.25f);
        Assert.Equal(AttackPhase.Idle, attack.Phase);
        Assert.Null(attack.Current);
    }

    [Fact]
    public void A_buffered_light_press_continues_the_combo_when_recovery_ends()
    {
        var attack = Sequence();
        attack.Press(AttackKind.Light);
        Run(attack, 0.0625f);
        attack.Press(AttackKind.Light);

        Run(attack, 0.4375f);

        Assert.Equal(AttackPhase.Windup, attack.Phase);
        Assert.Equal(1, attack.CurrentStep);
        Assert.Equal(2, attack.SwingNumber);
    }

    [Fact]
    public void A_light_press_within_the_combo_window_continues_and_after_it_starts_over()
    {
        var attack = Sequence();
        attack.Press(AttackKind.Light);
        Run(attack, 0.5f);
        Run(attack, 0.125f);
        attack.Press(AttackKind.Light);
        Assert.Equal(1, attack.CurrentStep);

        Run(attack, 0.5f);
        Run(attack, 0.375f);
        attack.Press(AttackKind.Light);
        Assert.Equal(0, attack.CurrentStep);
    }

    [Fact]
    public void After_the_last_step_the_combo_starts_over()
    {
        var attack = Sequence(steps: 2);
        attack.Press(AttackKind.Light);
        attack.Press(AttackKind.Light);
        Run(attack, 0.5f);
        Assert.Equal(1, attack.CurrentStep);

        attack.Press(AttackKind.Light);
        Run(attack, 0.5f);

        Assert.Equal(0, attack.CurrentStep);
        Assert.Equal(3, attack.SwingNumber);
    }

    [Fact]
    public void The_heavy_attack_spends_stamina_and_starts_the_combo_over()
    {
        var attack = Sequence();
        attack.Press(AttackKind.Light);
        attack.Press(AttackKind.Heavy);
        Run(attack, 0.5f);

        Assert.Equal(-1, attack.CurrentStep);
        Assert.Same(attack.Weapon.Heavy, attack.Current);
        Assert.Equal(70f, _stamina);

        Run(attack, 1.125f);
        attack.Press(AttackKind.Light);
        Assert.Equal(0, attack.CurrentStep);
    }

    [Fact]
    public void Without_enough_stamina_the_attack_does_not_start()
    {
        _stamina = 10;
        var attack = Sequence();

        attack.Press(AttackKind.Heavy);

        Assert.Equal(AttackPhase.Idle, attack.Phase);
        Assert.Equal(0, attack.SwingNumber);
        Assert.Equal(10f, _stamina);
    }

    [Fact]
    public void The_last_buffered_press_wins()
    {
        var attack = Sequence();
        attack.Press(AttackKind.Light);
        attack.Press(AttackKind.Heavy);
        attack.Press(AttackKind.Light);

        Run(attack, 0.5f);

        Assert.Equal(1, attack.CurrentStep);
    }

    [Fact]
    public void Cancelling_ends_the_attack_clears_the_buffer_and_starts_the_combo_over()
    {
        var attack = Sequence();
        attack.Press(AttackKind.Light);
        Run(attack, 0.25f);
        attack.Press(AttackKind.Light);

        attack.Cancel();
        Run(attack, 1f);

        Assert.Equal(AttackPhase.Idle, attack.Phase);
        attack.Press(AttackKind.Light);
        Assert.Equal(0, attack.CurrentStep);
    }

    [Fact]
    public void A_long_frame_carries_leftover_time_through_several_phases()
    {
        var attack = Sequence();
        attack.Press(AttackKind.Light);
        attack.Tick(0.125f);

        attack.Tick(0.25f);

        Assert.Equal(AttackPhase.Recovery, attack.Phase);
        attack.Tick(0.125f);
        Assert.Equal(AttackPhase.Idle, attack.Phase);
    }

    [Fact]
    public void With_no_combo_window_a_buffered_light_press_still_continues_the_combo()
    {
        var attack = Sequence(comboWindow: 0f);
        attack.Press(AttackKind.Light);
        attack.Press(AttackKind.Light);

        Run(attack, 0.5f);

        Assert.Equal(1, attack.CurrentStep);
    }

    [Fact]
    public void An_active_phase_shorter_than_the_leftover_time_is_still_seen_for_one_tick()
    {
        var attack = Sequence();
        attack.Press(AttackKind.Light);

        attack.Tick(0.3f);
        Assert.Equal(AttackPhase.Active, attack.Phase);

        attack.Tick(0f);
        Assert.Equal(AttackPhase.Recovery, attack.Phase);
    }

    [Fact]
    public void A_buffered_press_without_the_stamina_is_dropped()
    {
        _stamina = 30;
        var attack = Sequence();
        attack.Press(AttackKind.Heavy);
        attack.Press(AttackKind.Heavy);

        Run(attack, 1.125f);

        Assert.Equal(AttackPhase.Idle, attack.Phase);
        Assert.Equal(1, attack.SwingNumber);
    }

    // Ticks in exact 1/64 s steps, the way frames arrive.
    private static void Run(AttackSequence attack, float seconds)
    {
        for (var t = 0f; t < seconds; t += 1f / 64f)
        {
            attack.Tick(1f / 64f);
        }
    }

    [Theory]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    public void A_bad_delta_throws(float delta)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Sequence().Tick(delta));
    }
}
