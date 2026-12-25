using Game.Domain.Combat.Contracts;
using static Game.Domain.Tests.Combat.CombatTestData;

namespace Game.Domain.Tests.Combat;

public class EncounterTickResultTests
{
    [Fact]
    public void Nobody_is_defeated_while_both_sides_live()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out _);

        Assert.Equal(new EncounterTickResult(false, false, Team.None), fixture.Encounter.Tick(0.016f));
    }

    [Fact]
    public void An_empty_side_is_not_defeated()
    {
        using var fixture = new EncounterFixture();
        fixture.Encounter.Add(Player());

        Assert.Equal(new EncounterTickResult(false, false, Team.None), fixture.Encounter.Tick(0.016f));
    }

    [Fact]
    public void Killing_the_last_enemy_defeats_the_enemies()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out _);
        _ = fixture.Encounter.ResolveHit(PlayerId, EnemyId, new Hit(Team.Player, 1_000));

        Assert.Equal(new EncounterTickResult(false, true, Team.Enemy), fixture.Encounter.Tick(0.016f));
    }

    [Fact]
    public void Enemies_are_defeated_only_when_every_present_enemy_is_dead()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out _);
        fixture.Encounter.Add(Enemy(SecondEnemyId));
        _ = fixture.Encounter.ResolveHit(PlayerId, EnemyId, new Hit(Team.Player, 1_000));

        Assert.False(fixture.Encounter.Tick(0.016f).EnemiesDefeated);
    }

    [Fact]
    public void Killing_the_player_defeats_the_player()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out _);
        _ = fixture.Encounter.ResolveHit(EnemyId, PlayerId, new Hit(Team.Enemy, 1_000));

        Assert.Equal(new EncounterTickResult(true, false, Team.Player), fixture.Encounter.Tick(0.016f));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void When_both_sides_fall_in_one_frame_the_result_says_which_fell_first(bool playerFirst)
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out _);
        var killPlayer = () => fixture.Encounter.ResolveHit(EnemyId, PlayerId, new Hit(Team.Enemy, 1_000));
        var killEnemy = () => fixture.Encounter.ResolveHit(PlayerId, EnemyId, new Hit(Team.Player, 1_000));

        _ = playerFirst ? killPlayer() : killEnemy();
        _ = playerFirst ? killEnemy() : killPlayer();

        var result = fixture.Encounter.Tick(0.016f);
        Assert.True(result.PlayerDefeated);
        Assert.True(result.EnemiesDefeated);
        Assert.Equal(playerFirst ? Team.Player : Team.Enemy, result.FirstDefeated);
    }

    [Fact]
    public void A_new_wave_undoes_the_enemies_defeat()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out _);
        _ = fixture.Encounter.ResolveHit(PlayerId, EnemyId, new Hit(Team.Player, 1_000));
        Assert.True(fixture.Encounter.Tick(0.016f).EnemiesDefeated);

        fixture.Encounter.Add(Enemy(SecondEnemyId));

        Assert.Equal(new EncounterTickResult(false, false, Team.None), fixture.Encounter.Tick(0.016f));
    }

    [Fact]
    public void Removing_the_dead_keeps_the_defeat()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out _);
        _ = fixture.Encounter.ResolveHit(PlayerId, EnemyId, new Hit(Team.Player, 1_000));
        _ = fixture.Encounter.Remove(EnemyId);

        Assert.Equal(new EncounterTickResult(false, true, Team.Enemy), fixture.Encounter.Tick(0.016f));
    }
}
