using Game.Domain.Combat.Contracts;
using static Game.Domain.Tests.Combat.CombatTestData;

namespace Game.Domain.Tests.Combat;

public class EncounterEventTests
{
    [Fact]
    public void Events_are_published_once_at_the_end_of_the_tick_in_the_order_combatants_were_added()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out _);
        _ = fixture.Encounter.ResolveHit(PlayerId, EnemyId, new Hit(Team.Player, 10));
        _ = fixture.Encounter.TryStartDodge(PlayerId);
        Assert.Empty(fixture.Published);

        fixture.Encounter.Tick(0.016f);
        fixture.Encounter.Tick(0.016f);

        Assert.Equal([new DodgeStarted(PlayerId), new DamageDealt(PlayerId, EnemyId, 10, 90)], fixture.Published);
    }

    [Fact]
    public void A_removed_combatants_events_are_still_published()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out _);
        _ = fixture.Encounter.ResolveHit(PlayerId, EnemyId, new Hit(Team.Player, 500));

        Assert.True(fixture.Encounter.Remove(EnemyId));
        Assert.False(fixture.Encounter.Remove(EnemyId));
        fixture.Encounter.Tick(0.016f);

        Assert.Contains(new EnemyKilled(EnemyId, PlayerId), fixture.Published);
        Assert.False(fixture.Encounter.TryGet(EnemyId, out _));
        Assert.Equal(1, fixture.Encounter.Count);
    }

    [Fact]
    public void Dequeue_takes_the_pending_events_so_the_next_tick_publishes_nothing()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out _);
        _ = fixture.Encounter.ResolveHit(PlayerId, EnemyId, new Hit(Team.Player, 100));

        var drained = fixture.Encounter.DequeueEvents();
        fixture.Encounter.Tick(0.016f);

        Assert.Equal([new DamageDealt(PlayerId, EnemyId, 100, 0), new EnemyKilled(EnemyId, PlayerId)], drained);
        Assert.Empty(fixture.Published);
        Assert.Empty(fixture.Encounter.DequeueEvents());
    }

    [Fact]
    public void A_handler_that_changes_the_encounter_during_delivery_does_not_disturb_the_batch()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out _);
        using var remover = fixture.Bus.Subscribe<EnemyKilled>(e => fixture.Encounter.Remove(e.Enemy));
        _ = fixture.Encounter.ResolveHit(PlayerId, EnemyId, new Hit(Team.Player, 100));

        fixture.Encounter.Tick(0.016f);

        Assert.Equal(2, fixture.Published.Count);
        Assert.False(fixture.Encounter.TryGet(EnemyId, out _));
    }

    [Fact]
    public void Ticking_from_an_event_handler_throws()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out _);
        using var ticker = fixture.Bus.Subscribe<DodgeStarted>(_ => fixture.Encounter.Tick(0.016f));
        _ = fixture.Encounter.TryStartDodge(PlayerId);

        // The debug bus collects handler exceptions and rethrows them together.
        var exception = Assert.Throws<AggregateException>(() => fixture.Encounter.Tick(0.016f));

        _ = Assert.IsType<InvalidOperationException>(Assert.Single(exception.InnerExceptions));
        fixture.Encounter.Tick(0.016f);
    }

    [Fact]
    public void Adding_the_same_id_twice_throws()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out _);

        _ = Assert.Throws<ArgumentException>(() => fixture.Encounter.Add(Enemy()));
    }

    [Theory]
    [InlineData(-0.1f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void An_invalid_delta_throws(float delta)
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out _);

        _ = Assert.Throws<ArgumentOutOfRangeException>(() => fixture.Encounter.Tick(delta));
    }
}
