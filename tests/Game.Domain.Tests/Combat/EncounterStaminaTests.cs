using Game.Domain.Combat.Contracts;
using static Game.Domain.Tests.Combat.CombatTestData;

namespace Game.Domain.Tests.Combat;

public class EncounterStaminaTests
{
    [Fact]
    public void A_dodge_spends_stamina_and_starts_the_dodge_and_its_invulnerability()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out var player, out _);

        Assert.True(fixture.Encounter.TryStartDodge(PlayerId));

        Assert.Equal(MaxStamina - DodgeCost, player.Stamina);
        Assert.True(player.IsDodging);
        Assert.True(player.IsInvulnerable);
        Assert.Equal(DodgeDuration, player.DodgeRemaining, 5);
        Assert.Equal(HitOutcome.Invulnerable, fixture.Encounter.ResolveHit(EnemyId, PlayerId, new Hit(Team.Enemy, 10)).Outcome);
    }

    [Fact]
    public void Dodge_invulnerability_and_the_dodge_end_on_their_own_timers()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out var player, out _);
        _ = fixture.Encounter.TryStartDodge(PlayerId);

        fixture.Encounter.Tick(0.2f);
        Assert.False(player.IsInvulnerable);
        Assert.True(player.IsDodging);

        fixture.Encounter.Tick(0.2f);
        Assert.False(player.IsDodging);
    }

    [Fact]
    public void A_dodge_is_recorded_and_published_at_the_next_tick()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out _);
        _ = fixture.Encounter.TryStartDodge(PlayerId);
        Assert.Empty(fixture.Published);

        fixture.Encounter.Tick(0.016f);

        Assert.Equal([new DodgeStarted(PlayerId)], fixture.Published);
    }

    [Fact]
    public void No_dodge_while_dodging_without_stamina_or_when_dead()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out var player, out _);
        Assert.True(fixture.Encounter.TryStartDodge(PlayerId));
        Assert.False(fixture.Encounter.TryStartDodge(PlayerId));

        Assert.True(fixture.Encounter.TrySpendStamina(PlayerId, player.Stamina - (DodgeCost - 1)));
        fixture.Encounter.Tick(DodgeDuration);
        Assert.False(player.IsDodging);
        Assert.False(fixture.Encounter.TryStartDodge(PlayerId));

        Assert.False(fixture.Encounter.TryStartDodge(new CombatantId(99)));
        _ = fixture.Encounter.ResolveHit(PlayerId, EnemyId, new Hit(Team.Player, 1_000));
        Assert.False(fixture.Encounter.TryStartDodge(EnemyId));
    }

    [Fact]
    public void Spending_needs_enough_stamina()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out var player, out _);

        Assert.False(fixture.Encounter.TrySpendStamina(PlayerId, MaxStamina + 1));
        Assert.Equal(MaxStamina, player.Stamina);
        Assert.True(fixture.Encounter.TrySpendStamina(PlayerId, MaxStamina));
        Assert.Equal(0, player.Stamina);
        Assert.False(fixture.Encounter.TrySpendStamina(new CombatantId(99), 1));
    }

    [Theory]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void Spending_an_invalid_amount_throws(float amount)
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out _);

        _ = Assert.Throws<ArgumentOutOfRangeException>(() => fixture.Encounter.TrySpendStamina(PlayerId, amount));
    }

    [Fact]
    public void Stamina_regenerates_after_the_delay_at_the_regen_rate()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out var player, out _);
        _ = fixture.Encounter.TrySpendStamina(PlayerId, 60);

        fixture.Encounter.Tick(StaminaRegenDelay);
        Assert.Equal(40, player.Stamina, 4);

        fixture.Encounter.Tick(0.2f);
        Assert.Equal(40 + (StaminaRegen * 0.2f), player.Stamina, 4);
    }

    [Fact]
    public void The_part_of_a_tick_after_the_delay_counts_as_regen()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out var player, out _);
        _ = fixture.Encounter.TrySpendStamina(PlayerId, 60);

        fixture.Encounter.Tick(StaminaRegenDelay + 0.1f);

        Assert.Equal(40 + (StaminaRegen * 0.1f), player.Stamina, 3);
    }

    [Fact]
    public void Spending_again_restarts_the_delay()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out var player, out _);
        _ = fixture.Encounter.TrySpendStamina(PlayerId, 60);
        fixture.Encounter.Tick(0.4f);

        _ = fixture.Encounter.TrySpendStamina(PlayerId, 10);
        fixture.Encounter.Tick(0.4f);

        Assert.Equal(30, player.Stamina, 4);
    }

    [Fact]
    public void Regen_stops_at_max_stamina()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out var player, out _);
        _ = fixture.Encounter.TrySpendStamina(PlayerId, 10);

        fixture.Encounter.Tick(10f);

        Assert.Equal(MaxStamina, player.Stamina);
    }

    [Fact]
    public void Regen_summed_from_frame_deltas_still_pays_an_exact_cost()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out var player, out _);
        _ = fixture.Encounter.TrySpendStamina(PlayerId, MaxStamina);
        fixture.Encounter.Tick(StaminaRegenDelay);

        // 0.6 s of regen at 50/s is 30 stamina, summed from frame-sized float deltas.
        for (var i = 0; i < 36; i++)
        {
            fixture.Encounter.Tick(1f / 60f);
        }

        Assert.Equal(DodgeCost, player.Stamina, 2);
        Assert.True(fixture.Encounter.TryStartDodge(PlayerId));
    }

    [Fact]
    public void The_dead_do_not_regenerate()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out var player, out _);
        _ = fixture.Encounter.TrySpendStamina(PlayerId, 50);
        _ = fixture.Encounter.ResolveHit(EnemyId, PlayerId, new Hit(Team.Enemy, 1_000));

        fixture.Encounter.Tick(10f);

        Assert.Equal(50, player.Stamina);
        Assert.False(fixture.Encounter.TrySpendStamina(PlayerId, 1));
    }
}
