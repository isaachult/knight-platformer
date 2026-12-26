using Game.Domain.Combat;
using Game.Domain.Combat.Contracts;
using Game.Domain.Content;
using Game.Domain.Shared.Config;
using Game.Domain.Shared.Stats;

namespace Game.Domain.Tests.Combat;

public class CombatantFactoryTests
{
    private static readonly ContentFolder Stats = new("stats", "stat");
    private static readonly ContentFolder Players = new("players", "player");

    [Fact]
    public void The_player_gets_its_base_stats_over_the_defaults_and_starts_full()
    {
        var content = Content(("stat.max_health", 120f), ("stat.move_speed", 7f));
        var player = content.Get(PlayerDefinition.DefaultId);

        var combatant = CombatantFactory.CreatePlayer(CombatTestData.PlayerId, player, content, GameConfig.ForTests);

        Assert.Equal(CombatTestData.PlayerId, combatant.Id);
        Assert.Equal(Team.Player, combatant.Team);
        Assert.Equal(120, combatant.MaxHealth);
        Assert.Equal(120, combatant.Health);
        Assert.Equal(combatant.MaxStamina, combatant.Stamina);
        Assert.Equal(7f, combatant.Stats.Value(CoreStats.MoveSpeed));
        Assert.Equal(MoveAccelerationDefault, combatant.Stats.Value(CoreStats.MoveAcceleration));
    }

    [Fact]
    public void An_enemy_gets_its_base_stats_and_the_enemy_team()
    {
        var content = Content();
        var enemy = Enemies.EnemyTestData.Enemy();

        var combatant = CombatantFactory.CreateEnemy(new CombatantId(7), enemy, content, GameConfig.ForTests);

        Assert.Equal(Team.Enemy, combatant.Team);
        Assert.Equal(60, combatant.MaxHealth);
        Assert.Equal(60, combatant.Health);
    }

    [Fact]
    public void Every_stat_in_the_content_is_on_the_combatant()
    {
        var content = Content();

        var combatant = CombatantFactory.CreatePlayer(CombatTestData.PlayerId, content.Get(PlayerDefinition.DefaultId), content, GameConfig.ForTests);

        foreach (var stat in content.All<StatDefinition>())
        {
            Assert.Equal(stat.DefaultValue, combatant.Stats.Value(stat.Id));
        }
    }

    private const float MoveAccelerationDefault = 40f;

    private static ContentRegistry Content(params (string? Stat, float Value)[] baseStats)
    {
        var builder = new ContentRegistryBuilder();
        builder.AddFolder(Stats);
        builder.AddFolder(Players);
        builder.SetConfig(new ContentSource("config", "game_config.tres"), GameConfig.ForTests, []);
        StatDefinition[] stats =
        [
            .. CombatTestData.Definitions(),
            new(CoreStats.MoveSpeed, 5, 0, 50),
            new(CoreStats.MoveAcceleration, MoveAccelerationDefault, 0, 1_000),
            new(CoreStats.MoveDeceleration, 60, 0, 1_000),
        ];
        foreach (var stat in stats)
        {
            builder.Add(Stats, stat.Id.ToString()["stat.".Length..] + ".tres", stat);
        }

        builder.Add(
            Players,
            "default.tres",
            PlayerDefinition.TryCreate(PlayerDefinition.DefaultId.ToString(), baseStats, "test_tag", out var player, out var problems)
                ? player
                : throw new InvalidOperationException(string.Join(" ", problems)));
        var result = builder.Build();
        Assert.Empty(result.Issues);
        return result.Content!.Registry;
    }
}
