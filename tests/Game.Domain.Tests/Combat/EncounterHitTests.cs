using Game.Domain.Combat.Contracts;
using Game.Domain.Shared.Stats;
using static Game.Domain.Tests.Combat.CombatTestData;

namespace Game.Domain.Tests.Combat;

public class EncounterHitTests
{
    [Fact]
    public void A_hit_deals_damage()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out var enemy);

        var result = fixture.Encounter.ResolveHit(PlayerId, EnemyId, new Hit(30));

        Assert.Equal(new HitResult(HitOutcome.Landed, 30, false, 0), result);
        Assert.Equal(70, enemy.Health);
    }

    [Theory]
    [InlineData(2.5f, 3)]
    [InlineData(2.49f, 2)]
    [InlineData(0.5f, 1)]
    [InlineData(0.4f, 0)]
    public void Damage_rounds_halves_away_from_zero(float damage, int expected)
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out var enemy);

        var result = fixture.Encounter.ResolveHit(PlayerId, EnemyId, new Hit(damage));

        Assert.Equal(expected, result.Damage);
        Assert.Equal(100 - expected, enemy.Health);
    }

    [Fact]
    public void Killing_an_enemy_records_damage_and_the_kill()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out var enemy);

        var result = fixture.Encounter.ResolveHit(PlayerId, EnemyId, new Hit(250));
        fixture.Encounter.Tick(0.016f);

        Assert.True(result.Killed);
        Assert.Equal(250, result.Damage);
        Assert.True(enemy.IsDead);
        Assert.Equal(0, enemy.Health);
        Assert.Equal([new DamageDealt(PlayerId, EnemyId, 250, 0), new EnemyKilled(EnemyId, PlayerId)], fixture.Published);
        Assert.Equal(0, fixture.Encounter.CountAlive(Team.Enemy));
    }

    [Fact]
    public void Killing_the_player_records_player_died()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out var player, out _);

        _ = fixture.Encounter.ResolveHit(EnemyId, PlayerId, new Hit(100));
        fixture.Encounter.Tick(0.016f);

        Assert.True(player.IsDead);
        Assert.Contains(new PlayerDied(PlayerId, EnemyId), fixture.Published);
        Assert.DoesNotContain(fixture.Published, e => e is EnemyKilled);
        Assert.Equal(0, fixture.Encounter.CountAlive(Team.Player));
    }

    [Fact]
    public void A_dead_target_ignores_hits()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out _);
        _ = fixture.Encounter.ResolveHit(PlayerId, EnemyId, new Hit(100));

        var result = fixture.Encounter.ResolveHit(PlayerId, EnemyId, new Hit(10));

        Assert.Equal(HitResult.Ignored(HitOutcome.TargetDead), result);
    }

    [Fact]
    public void Damage_starts_an_invulnerability_window_that_ends_on_tick()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out var enemy);
        _ = fixture.Encounter.ResolveHit(PlayerId, EnemyId, new Hit(10));

        Assert.True(enemy.IsInvulnerable);
        Assert.Equal(HitOutcome.Invulnerable, fixture.Encounter.ResolveHit(PlayerId, EnemyId, new Hit(10)).Outcome);
        Assert.Equal(90, enemy.Health);

        for (var i = 0; i < 4; i++)
        {
            fixture.Encounter.Tick(0.1f);
        }

        Assert.True(enemy.IsInvulnerable);
        fixture.Encounter.Tick(0.1f);
        Assert.False(enemy.IsInvulnerable);
        Assert.Equal(HitOutcome.Landed, fixture.Encounter.ResolveHit(PlayerId, EnemyId, new Hit(10)).Outcome);
    }

    [Fact]
    public void A_hit_that_rounds_to_zero_lands_without_invulnerability()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out var enemy);

        var result = fixture.Encounter.ResolveHit(PlayerId, EnemyId, new Hit(0.2f, Knockback: 5));
        fixture.Encounter.Tick(0.016f);

        Assert.Equal(new HitResult(HitOutcome.Landed, 0, false, 5), result);
        Assert.False(enemy.IsInvulnerable);
        Assert.Equal([new DamageDealt(PlayerId, EnemyId, 0, 100)], fixture.Published);
    }

    [Fact]
    public void Same_team_hits_are_ignored_without_friendly_fire()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out var enemy);
        var second = Enemy(SecondEnemyId);
        fixture.Encounter.Add(second);

        var result = fixture.Encounter.ResolveHit(SecondEnemyId, EnemyId, new Hit(10));

        Assert.Equal(HitResult.Ignored(HitOutcome.SameTeam), result);
        Assert.Equal(100, enemy.Health);
    }

    [Fact]
    public void Same_team_hits_land_with_friendly_fire()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out var enemy, friendlyFire: true);
        fixture.Encounter.Add(Enemy(SecondEnemyId));

        var result = fixture.Encounter.ResolveHit(SecondEnemyId, EnemyId, new Hit(10));

        Assert.True(result.Landed);
        Assert.Equal(90, enemy.Health);
    }

    [Fact]
    public void A_combatant_never_hits_itself()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out _, friendlyFire: true);

        Assert.Equal(HitOutcome.SameTeam, fixture.Encounter.ResolveHit(EnemyId, EnemyId, new Hit(10)).Outcome);
    }

    [Fact]
    public void Hits_involving_a_combatant_not_in_the_encounter_are_ignored()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out _);
        var stranger = new CombatantId(99);

        Assert.Equal(HitOutcome.NotInEncounter, fixture.Encounter.ResolveHit(stranger, EnemyId, new Hit(10)).Outcome);
        Assert.Equal(HitOutcome.NotInEncounter, fixture.Encounter.ResolveHit(PlayerId, stranger, new Hit(10)).Outcome);
    }

    [Fact]
    public void Knockback_resistance_reduces_knockback()
    {
        using var fixture = new EncounterFixture();
        fixture.Encounter.Add(Player());
        fixture.Encounter.Add(Enemy(knockbackResistance: 0.25f));

        var result = fixture.Encounter.ResolveHit(PlayerId, EnemyId, new Hit(10, Knockback: 8));

        Assert.Equal(6f, result.Knockback, 5);
    }

    [Fact]
    public void Max_health_rounds_like_damage()
    {
        using var fixture = new EncounterFixture();
        fixture.Encounter.Add(Player());
        var enemy = Enemy(baseValues: new Dictionary<StatId, float> { [CoreStats.MaxHealth] = 10.5f });
        fixture.Encounter.Add(enemy);

        var result = fixture.Encounter.ResolveHit(PlayerId, EnemyId, new Hit(10.5f));

        Assert.True(result.Killed);
    }

    [Theory]
    [InlineData(-1f, 0f)]
    [InlineData(float.NaN, 0f)]
    [InlineData(float.PositiveInfinity, 0f)]
    [InlineData(1f, -1f)]
    [InlineData(1f, float.NaN)]
    public void Invalid_hits_throw(float damage, float knockback)
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out _);

        _ = Assert.Throws<ArgumentOutOfRangeException>(() => fixture.Encounter.ResolveHit(PlayerId, EnemyId, new Hit(damage, knockback)));
    }
}
