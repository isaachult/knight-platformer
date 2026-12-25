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

        var result = fixture.Encounter.ResolveHit(PlayerId, EnemyId, new Hit(Team.Player, 30));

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

        var result = fixture.Encounter.ResolveHit(PlayerId, EnemyId, new Hit(Team.Player, damage));

        Assert.Equal(expected, result.Damage);
        Assert.Equal(100 - expected, enemy.Health);
    }

    [Fact]
    public void Killing_an_enemy_records_damage_and_the_kill()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out var enemy);

        var result = fixture.Encounter.ResolveHit(PlayerId, EnemyId, new Hit(Team.Player, 250));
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

        _ = fixture.Encounter.ResolveHit(EnemyId, PlayerId, new Hit(Team.Enemy, 100));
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
        _ = fixture.Encounter.ResolveHit(PlayerId, EnemyId, new Hit(Team.Player, 100));

        var result = fixture.Encounter.ResolveHit(PlayerId, EnemyId, new Hit(Team.Player, 10));

        Assert.Equal(HitResult.Ignored(HitOutcome.TargetDead), result);
    }

    [Fact]
    public void Damage_starts_an_invulnerability_window_that_ends_on_tick()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out var enemy);
        _ = fixture.Encounter.ResolveHit(PlayerId, EnemyId, new Hit(Team.Player, 10));

        Assert.True(enemy.IsInvulnerable);
        Assert.Equal(HitOutcome.Invulnerable, fixture.Encounter.ResolveHit(PlayerId, EnemyId, new Hit(Team.Player, 10)).Outcome);
        Assert.Equal(90, enemy.Health);

        for (var i = 0; i < 4; i++)
        {
            fixture.Encounter.Tick(0.1f);
        }

        Assert.True(enemy.IsInvulnerable);
        fixture.Encounter.Tick(0.1f);
        Assert.False(enemy.IsInvulnerable);
        Assert.Equal(HitOutcome.Landed, fixture.Encounter.ResolveHit(PlayerId, EnemyId, new Hit(Team.Player, 10)).Outcome);
    }

    [Fact]
    public void A_hit_that_rounds_to_zero_lands_without_invulnerability()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out var enemy);

        var result = fixture.Encounter.ResolveHit(PlayerId, EnemyId, new Hit(Team.Player, 0.2f, Knockback: 5));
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

        var result = fixture.Encounter.ResolveHit(SecondEnemyId, EnemyId, new Hit(Team.Enemy, 10));

        Assert.Equal(HitResult.Ignored(HitOutcome.SameTeam), result);
        Assert.Equal(100, enemy.Health);
    }

    [Fact]
    public void Same_team_hits_land_with_friendly_fire()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out var enemy, friendlyFire: true);
        fixture.Encounter.Add(Enemy(SecondEnemyId));

        var result = fixture.Encounter.ResolveHit(SecondEnemyId, EnemyId, new Hit(Team.Enemy, 10));

        Assert.True(result.Landed);
        Assert.Equal(90, enemy.Health);
    }

    [Fact]
    public void A_combatant_never_hits_itself()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out _, friendlyFire: true);

        Assert.Equal(HitOutcome.SameTeam, fixture.Encounter.ResolveHit(EnemyId, EnemyId, new Hit(Team.Enemy, 10)).Outcome);
    }

    [Fact]
    public void A_hit_on_a_target_not_in_the_encounter_is_ignored()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out _);

        var result = fixture.Encounter.ResolveHit(PlayerId, new CombatantId(99), new Hit(Team.Player, 10));

        Assert.Equal(HitResult.Ignored(HitOutcome.NotInEncounter), result);
    }

    [Fact]
    public void A_hit_from_an_attacker_that_left_the_encounter_still_lands_with_its_credit()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out var player, out _);
        Assert.True(fixture.Encounter.Remove(EnemyId));

        var result = fixture.Encounter.ResolveHit(EnemyId, PlayerId, new Hit(Team.Enemy, 10));
        fixture.Encounter.Tick(0.016f);

        Assert.True(result.Landed);
        Assert.Equal(90, player.Health);
        Assert.Equal([new DamageDealt(EnemyId, PlayerId, 10, 90)], fixture.Published);
    }

    [Fact]
    public void The_hits_team_decides_friendly_fire_not_the_attackers()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out var enemy);
        fixture.Encounter.Add(Enemy(SecondEnemyId));

        // An enemy-team projectile credited to a stranger is still same-team for the enemy.
        Assert.Equal(HitOutcome.SameTeam, fixture.Encounter.ResolveHit(new CombatantId(99), EnemyId, new Hit(Team.Enemy, 10)).Outcome);
        Assert.Equal(100, enemy.Health);
    }

    [Fact]
    public void A_neutral_hazard_hits_every_team_and_kills_without_a_killer()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out var player, out var enemy);

        Assert.True(fixture.Encounter.ResolveHit(default, EnemyId, new Hit(Team.None, 10)).Landed);
        Assert.True(fixture.Encounter.ResolveHit(default, PlayerId, new Hit(Team.None, 1_000)).Killed);
        fixture.Encounter.Tick(0.016f);

        Assert.Equal(90, enemy.Health);
        Assert.True(player.IsDead);
        Assert.Contains(new PlayerDied(PlayerId, default), fixture.Published);
    }

    [Fact]
    public void An_unknown_attacker_team_throws()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out _);

        _ = Assert.Throws<ArgumentOutOfRangeException>(() => fixture.Encounter.ResolveHit(PlayerId, EnemyId, new Hit((Team)99, 10)));
    }

    [Theory]
    [InlineData(3e9f)]
    [InlineData(float.MaxValue)]
    public void Huge_damage_is_capped_instead_of_overflowing(float damage)
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out var enemy);

        var result = fixture.Encounter.ResolveHit(PlayerId, EnemyId, new Hit(Team.Player, damage));

        Assert.Equal(int.MaxValue, result.Damage);
        Assert.True(result.Killed);
        Assert.Equal(0, enemy.Health);
    }

    [Fact]
    public void A_dodge_right_after_a_hit_keeps_the_longer_hit_window()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out var player, out _);
        _ = fixture.Encounter.ResolveHit(EnemyId, PlayerId, new Hit(Team.Enemy, 10));

        Assert.True(fixture.Encounter.TryStartDodge(PlayerId));

        Assert.Equal(HitInvulnerability, player.InvulnerableRemaining, 5);
        fixture.Encounter.Tick(DodgeInvulnerability + 0.1f);
        Assert.True(player.IsInvulnerable);
    }

    [Fact]
    public void Knockback_resistance_reduces_knockback()
    {
        using var fixture = new EncounterFixture();
        fixture.Encounter.Add(Player());
        fixture.Encounter.Add(Enemy(knockbackResistance: 0.25f));

        var result = fixture.Encounter.ResolveHit(PlayerId, EnemyId, new Hit(Team.Player, 10, Knockback: 8));

        Assert.Equal(6f, result.Knockback, 5);
    }

    [Fact]
    public void Max_health_rounds_like_damage()
    {
        using var fixture = new EncounterFixture();
        fixture.Encounter.Add(Player());
        var enemy = Enemy(baseValues: new Dictionary<StatId, float> { [CoreStats.MaxHealth] = 10.5f });
        fixture.Encounter.Add(enemy);

        var result = fixture.Encounter.ResolveHit(PlayerId, EnemyId, new Hit(Team.Player, 10.5f));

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

        _ = Assert.Throws<ArgumentOutOfRangeException>(() => fixture.Encounter.ResolveHit(PlayerId, EnemyId, new Hit(Team.Player, damage, knockback)));
    }
}
