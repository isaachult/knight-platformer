using Game.Domain.Combat;
using Game.Domain.Combat.Contracts;
using Game.Domain.Shared.Stats;
using static Game.Domain.Tests.Combat.CombatTestData;

namespace Game.Domain.Tests.Combat;

public sealed class HealChargesTests : IDisposable
{
    private readonly List<EncounterFixture> _fixtures = [];
    private EncounterFixture _fixture = null!;

    public void Dispose()
    {
        foreach (var fixture in _fixtures)
        {
            fixture.Dispose();
        }
    }

    private (Combatant Player, HealCharges Charges) Hurt(int count = 3, float damage = 60)
    {
        _fixture = EncounterFixture.WithPlayerAndEnemy(out var player, out _);
        _fixtures.Add(_fixture);
        Damage(damage);
        return (player, new HealCharges(player, count));
    }

    // A hit from the enemy, then past the hit invulnerability.
    private void Damage(float amount)
    {
        _ = _fixture.Encounter.ResolveHit(EnemyId, PlayerId, new Hit(Team.Enemy, amount));
        _fixture.Encounter.Tick(HitInvulnerability + 0.01f);
    }

    [Fact]
    public void A_use_takes_its_time_then_heals_and_spends_one_charge()
    {
        var (player, charges) = Hurt();
        var before = player.Health;

        Assert.True(charges.TryStart());
        Assert.Equal(0, charges.Tick(HealChargeSeconds / 2));
        Assert.True(charges.IsUsing);
        Assert.Equal(0.5f, charges.Progress, 3);
        Assert.Equal(3, charges.Count);

        var healed = charges.Tick(HealChargeSeconds / 2);

        Assert.Equal(40, healed);
        Assert.Equal(before + 40, player.Health);
        Assert.Equal(2, charges.Count);
        Assert.False(charges.IsUsing);
        Assert.Equal(0f, charges.Progress);
    }

    [Fact]
    public void The_heal_amount_and_time_follow_the_stats()
    {
        var (player, charges) = Hurt();
        player.Stats.AddGrant(SourceKind.Timed, Game.Domain.Shared.ContentKey.Parse("skill.test"), [new Modifier(CoreStats.HealChargeAmount, ModifierOp.Flat, 10), new Modifier(CoreStats.HealChargeSeconds, ModifierOp.Flat, 1)], null, 100);

        Assert.True(charges.TryStart());
        Assert.Equal(0, charges.Tick(1.5f));
        Assert.Equal(50, charges.Tick(0.5f));
    }

    [Fact]
    public void Damage_during_the_use_interrupts_it_and_keeps_the_charge()
    {
        var (_, charges) = Hurt();
        Assert.True(charges.TryStart());
        charges.Tick(0.1f);

        _ = _fixture.Encounter.ResolveHit(EnemyId, PlayerId, new Hit(Team.Enemy, 5));
        var healed = charges.Tick(0.1f);

        Assert.Equal(0, healed);
        Assert.False(charges.IsUsing);
        Assert.Equal(3, charges.Count);
    }

    [Fact]
    public void A_dodge_during_the_use_interrupts_it()
    {
        var (_, charges) = Hurt();
        Assert.True(charges.TryStart());

        Assert.True(_fixture.Encounter.TryStartDodge(PlayerId));
        charges.Tick(0.1f);

        Assert.False(charges.IsUsing);
        Assert.Equal(3, charges.Count);
    }

    [Fact]
    public void Interrupt_stops_the_use_without_spending()
    {
        var (_, charges) = Hurt();
        Assert.True(charges.TryStart());

        charges.Interrupt();

        Assert.Equal(0, charges.Tick(HealChargeSeconds * 2));
        Assert.Equal(3, charges.Count);
    }

    [Fact]
    public void It_does_not_start_at_full_health_without_charges_while_using_or_when_dead()
    {
        Assert.False(new HealCharges(Player(), 3).TryStart());

        var (_, empty) = Hurt(count: 0);
        Assert.False(empty.TryStart());

        var (_, charges) = Hurt();
        Assert.True(charges.TryStart());
        Assert.False(charges.TryStart());

        var (dead, deadCharges) = Hurt(damage: 10_000);
        Assert.True(dead.IsDead);
        Assert.False(deadCharges.TryStart());
    }

    [Fact]
    public void Charges_run_out_and_refill_up_to_the_max()
    {
        var (_, charges) = Hurt(count: 2, damage: 50);
        for (var i = 0; i < 2; i++)
        {
            Assert.True(charges.TryStart());
            charges.Tick(HealChargeSeconds);
            Damage(30);
        }

        Assert.Equal(0, charges.Count);
        Assert.False(charges.TryStart());

        charges.Refill(1);
        Assert.Equal(1, charges.Count);
        charges.Refill(int.MaxValue);
        Assert.Equal(2, charges.Count);
    }

    [Fact]
    public void Bad_arguments_are_refused()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new HealCharges(Player(), -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new HealCharges(Player(), 1).Refill(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new HealCharges(Player(), 1).Tick(float.NaN));
        var bare = new Combatant(PlayerId, Team.Player, Definitions().Where(d => d.Id != CoreStats.HealChargeAmount));
        Assert.Throws<ArgumentException>(() => new HealCharges(bare, 1));
    }

    [Fact]
    public void Healed_to_full_by_something_else_during_the_use_keeps_the_charge()
    {
        var (_, charges) = Hurt(damage: 20);
        Assert.True(charges.TryStart());

        _fixture.Encounter.ApplyEffects(
            Effects.EffectTestData.List(new Game.Domain.Combat.Effects.HealEffect(100)),
            Effects.EffectTestData.PlayerOnEnemy);
        var healed = charges.Tick(HealChargeSeconds);

        Assert.Equal(0, healed);
        Assert.Equal(3, charges.Count);
        Assert.False(charges.IsUsing);
    }
}
