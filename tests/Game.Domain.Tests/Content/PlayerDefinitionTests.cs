using Game.Domain.Combat;
using Game.Domain.Combat.Contracts;
using Game.Domain.Content;
using Game.Domain.Shared;
using Game.Domain.Shared.Config;
using Game.Domain.Shared.Stats;
using Game.Domain.Tests.Combat;

namespace Game.Domain.Tests.Content;

public class PlayerDefinitionTests
{
    private static readonly ContentFolder Stats = new("stats", "stat");
    private static readonly ContentFolder Players = new("players", "player");

    [Fact]
    public void A_valid_player_maps_its_base_stats_in_file_order()
    {
        Assert.True(PlayerDefinition.TryCreate(
            "player.default",
            [("stat.hit_invulnerability", 0.5f), ("stat.max_health", 120f)],
            "test_tag",
            out var player,
            out var problems));

        Assert.Empty(problems);
        Assert.Equal("test_tag", player!.LureTag);
        Assert.Equal(PlayerDefinition.DefaultId, player.Id);
        Assert.Equal(
            [new StatValue(CoreStats.HitInvulnerability, 0.5f), new StatValue(CoreStats.MaxHealth, 120f)],
            player.BaseStats);
        Assert.Equal(120f, player.BaseStatValues[CoreStats.MaxHealth]);
    }

    [Fact]
    public void A_player_with_no_base_stats_is_valid()
    {
        Assert.True(PlayerDefinition.TryCreate("player.plain", [], "test_tag", out var player, out _));
        Assert.Empty(player.BaseStats);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("default")]
    [InlineData("stat.default")]
    [InlineData("player.Default")]
    public void The_id_must_be_a_player_id(string? id)
    {
        Assert.False(PlayerDefinition.TryCreate(id, [], "test_tag", out var player, out var problems));

        Assert.Null(player);
        Assert.Contains("player ID", Assert.Single(problems), StringComparison.Ordinal);
    }

    [Fact]
    public void An_entry_without_a_stat_is_reported_by_its_position()
    {
        Assert.False(PlayerDefinition.TryCreate("player.default", [("stat.max_health", 1), (null, 1)], "test_tag", out _, out var problems));

        Assert.Equal("Base stat 2 has no stat set.", Assert.Single(problems));
    }

    [Fact]
    public void An_entry_must_name_a_stat()
    {
        Assert.False(PlayerDefinition.TryCreate("player.default", [("player.other", 1)], "test_tag", out _, out var problems));

        Assert.Contains("is not a stat ID", Assert.Single(problems), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void Values_must_be_finite(float value)
    {
        Assert.False(PlayerDefinition.TryCreate("player.default", [("stat.max_health", value)], "test_tag", out _, out var problems));

        Assert.Contains("finite", Assert.Single(problems), StringComparison.Ordinal);
    }

    [Fact]
    public void A_stat_may_be_set_only_once()
    {
        Assert.False(PlayerDefinition.TryCreate("player.default", [("stat.max_health", 1), ("stat.max_health", 2)], "test_tag", out _, out var problems));

        Assert.Contains("more than once", Assert.Single(problems), StringComparison.Ordinal);
    }

    [Fact]
    public void Every_problem_is_reported_at_once()
    {
        Assert.False(PlayerDefinition.TryCreate("bad", [(null, 1), ("stat.x", float.NaN)], "test_tag", out _, out var problems));

        Assert.Equal(3, problems.Count);
    }

    [Fact]
    public void It_references_every_stat_it_sets()
    {
        Assert.True(PlayerDefinition.TryCreate("player.default", [("stat.max_health", 1), ("stat.dodge_cost", 2)], "test_tag", out var player, out _));
        var references = new List<ContentKey>();

        player.CollectReferences(references);

        Assert.Equal([CoreStats.MaxHealth.Key, CoreStats.DodgeCost.Key], references);
    }

    [Fact]
    public void A_player_referencing_a_missing_stat_is_rejected_with_its_file_path()
    {
        var builder = NewBuilder();
        builder.Add(Stats, "max_health.tres", new StatDefinition(CoreStats.MaxHealth, 100, 1, 9_999));
        builder.Add(Players, "default.tres", Player(("stat.max_health", 120), ("stat.missing", 1)));

        var result = builder.Build();

        var issue = Assert.Single(result.Issues);
        Assert.Equal(ContentIssueKind.DanglingReference, issue.Kind);
        Assert.Equal("players/default.tres", issue.Source);
        Assert.Contains("stat.missing", issue.Message, StringComparison.Ordinal);
        Assert.False(result.Content!.Registry.TryGet(PlayerDefinition.DefaultId, out _));
    }

    [Fact]
    public void A_player_whose_stats_exist_is_registered()
    {
        var builder = NewBuilder();
        builder.Add(Stats, "max_health.tres", new StatDefinition(CoreStats.MaxHealth, 100, 1, 9_999));
        builder.Add(Players, "default.tres", Player(("stat.max_health", 120)));

        var result = builder.Build();

        Assert.Empty(result.Issues);
        Assert.True(result.Content!.Registry.TryGet(PlayerDefinition.DefaultId, out var player));
        Assert.Equal(120f, player.BaseStatValues[CoreStats.MaxHealth]);
    }

    [Fact]
    public void Its_base_stats_feed_a_combatant()
    {
        var player = Player(("stat.max_health", 120), ("stat.hit_invulnerability", 0.75f));

        var combatant = new Combatant(CombatTestData.PlayerId, Team.Player, CombatTestData.Definitions(), player.BaseStatValues);

        Assert.Equal(120, combatant.Health);
        Assert.Equal(0.75f, combatant.Stats.Value(CoreStats.HitInvulnerability));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Cat")]
    [InlineData("tag_")]
    public void A_player_needs_a_snake_case_lure_tag(string? tag)
    {
        Assert.False(PlayerDefinition.TryCreate("player.default", [], tag, out var player, out var problems));

        Assert.Null(player);
        Assert.Contains(problems, p => p.Contains("lure tag", StringComparison.Ordinal));
    }

    private static PlayerDefinition Player(params (string? Stat, float Value)[] baseStats) =>
        PlayerDefinition.TryCreate("player.default", baseStats, "test_tag", out var player, out var problems)
            ? player
            : throw new InvalidOperationException(string.Join(" ", problems));

    private static ContentRegistryBuilder NewBuilder()
    {
        var builder = new ContentRegistryBuilder();
        builder.AddFolder(Stats);
        builder.AddFolder(Players);
        builder.SetConfig(new ContentSource("config", "game_config.tres"), GameConfig.ForTests, []);
        return builder;
    }
}
