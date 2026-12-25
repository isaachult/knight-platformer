using Game.Domain.Content;
using Game.Domain.Shared;
using Game.Domain.Shared.Config;
using Game.Domain.Shared.Random;
using Game.Domain.Shared.Stats;

namespace Game.Domain.Tests.Content;

public class ContentRegistryBuilderTests
{
    private static readonly ContentFolder Items = new("items", "item");
    private static readonly ContentFolder Parts = new("parts", "part");

    private static ContentRegistryBuilder NewBuilder(bool withConfig = true)
    {
        var builder = new ContentRegistryBuilder();
        builder.AddFolder(Items);
        builder.AddFolder(Parts);
        if (withConfig)
        {
            builder.SetConfig(new ContentSource("config", "game_config.tres"), GameConfig.ForTests, []);
        }

        return builder;
    }

    private static IEnumerable<ContentIssueKind> Kinds(ContentLoadResult result) => result.Issues.Select(i => i.Kind);

    [Fact]
    public void Valid_items_are_registered_and_found_by_id()
    {
        var builder = NewBuilder();
        builder.Add(Items, "apple.tres", new TestItem("item.apple", "part.stem"));
        builder.Add(Parts, "stem.tres", new TestPart("part.stem"));

        var result = builder.Build();

        Assert.Empty(result.Issues);
        Assert.NotNull(result.Content);
        var registry = result.Content.Registry;
        Assert.Equal(2, registry.Count);
        Assert.True(registry.TryGet(ContentId<TestItem>.Parse("item.apple"), out var apple));
        Assert.Equal("item.apple", apple.Id);
        Assert.Equal(GameConfig.ForTests, result.Content.Config);
    }

    [Fact]
    public void Default_id_is_rejected()
    {
        var builder = NewBuilder();
        builder.Add(Items, "apple.tres", new BadKeyItem());

        var result = builder.Build();

        Assert.Equal([ContentIssueKind.InvalidId], Kinds(result));
        Assert.Equal(0, result.Content!.Registry.Count);
    }

    [Fact]
    public void Id_prefix_must_match_the_folder()
    {
        var builder = NewBuilder();
        builder.Add(Items, "stem.tres", new TestPart("part.stem"));

        var result = builder.Build();

        Assert.Contains(ContentIssueKind.WrongFolder, Kinds(result));
        Assert.Equal(0, result.Content!.Registry.Count);
    }

    [Theory]
    [InlineData("Apple.tres")]
    [InlineData("apple pie.tres")]
    [InlineData("1apple.tres")]
    [InlineData("apple__pie.tres")]
    [InlineData(".tres")]
    public void File_name_must_be_lowercase_snake_case(string fileName)
    {
        var builder = NewBuilder();
        builder.Add(Items, fileName, new TestItem("item.apple"));

        var result = builder.Build();

        Assert.Contains(ContentIssueKind.InvalidFileName, Kinds(result));
        Assert.Equal(0, result.Content!.Registry.Count);
    }

    [Theory]
    [InlineData("apple.txt")]
    [InlineData("apple.tscn")]
    [InlineData("apple")]
    public void Only_resource_extensions_are_accepted(string fileName)
    {
        var builder = NewBuilder();
        builder.Add(Items, fileName, new TestItem("item.apple"));

        var result = builder.Build();

        Assert.Contains(ContentIssueKind.InvalidFileName, Kinds(result));
        Assert.Equal(0, result.Content!.Registry.Count);
    }

    [Fact]
    public void Resource_extensions_res_and_tres_are_both_accepted()
    {
        var builder = NewBuilder();
        builder.Add(Items, "apple.res", new TestItem("item.apple"));
        builder.Add(Items, "pear.tres", new TestItem("item.pear"));

        Assert.Empty(builder.Build().Issues);
    }

    [Fact]
    public void File_name_that_differs_from_the_id_is_a_warning_and_the_item_is_kept()
    {
        var builder = NewBuilder();
        builder.Add(Items, "pear.tres", new TestItem("item.apple"));

        var result = builder.Build();

        var issue = Assert.Single(result.Issues);
        Assert.Equal(ContentIssueSeverity.Warning, issue.Severity);
        Assert.Equal(ContentIssueKind.FileNameMismatch, issue.Kind);
        Assert.False(result.HasErrors);
        Assert.Equal(1, result.WarningCount);
        Assert.Equal(1, result.Content!.Registry.Count);
    }

    [Fact]
    public void Duplicate_ids_reject_both_items()
    {
        var builder = NewBuilder();
        builder.Add(Items, "apple.tres", new TestItem("item.apple"));
        builder.Add(Items, "apple_copy.tres", new TestItem("item.apple"));

        var result = builder.Build();

        Assert.Equal(2, result.Issues.Count(i => i.Kind == ContentIssueKind.DuplicateId));
        Assert.Contains(result.Issues, i => i.Kind == ContentIssueKind.DuplicateId && i.Message.Contains("apple_copy.tres", StringComparison.Ordinal));
        Assert.Equal(0, result.Content!.Registry.Count);
    }

    [Fact]
    public void Dangling_reference_invalidates_the_item()
    {
        var builder = NewBuilder();
        builder.Add(Items, "apple.tres", new TestItem("item.apple", "part.missing"));
        builder.Add(Items, "pear.tres", new TestItem("item.pear"));

        var result = builder.Build();

        Assert.Equal([ContentIssueKind.DanglingReference], Kinds(result));
        Assert.Equal(["item.pear"], result.Content!.Registry.Keys.Select(k => k.ToString()));
    }

    [Fact]
    public void Invalidation_is_transitive()
    {
        var builder = NewBuilder();
        builder.Add(Items, "a.tres", new TestItem("item.a", "item.b"));
        builder.Add(Items, "b.tres", new TestItem("item.b", "item.c"));
        builder.Add(Items, "c.tres", new TestItem("item.c", "item.nowhere"));

        var result = builder.Build();

        Assert.Equal(0, result.Content!.Registry.Count);
        Assert.Equal(1, result.Issues.Count(i => i.Kind == ContentIssueKind.DanglingReference));
        Assert.Equal(2, result.Issues.Count(i => i.Kind == ContentIssueKind.DependsOnInvalid));
    }

    [Fact]
    public void Reference_cycles_between_valid_items_are_kept()
    {
        var builder = NewBuilder();
        builder.Add(Items, "a.tres", new TestItem("item.a", "item.b"));
        builder.Add(Items, "b.tres", new TestItem("item.b", "item.a", "item.b"));

        var result = builder.Build();

        Assert.Empty(result.Issues);
        Assert.Equal(2, result.Content!.Registry.Count);
    }

    [Fact]
    public void Load_failures_are_errors()
    {
        var builder = NewBuilder();
        builder.AddFailure(new ContentSource("items", "broken.tres"), ContentIssueKind.LoadFailed, "could not load");

        var result = builder.Build();

        var issue = Assert.Single(result.Issues);
        Assert.Equal(ContentIssueSeverity.Error, issue.Severity);
        Assert.Equal("items/broken.tres", issue.Source);
        Assert.True(result.HasErrors);
        Assert.NotNull(result.Content);
    }

    [Fact]
    public void Missing_config_means_no_loaded_content()
    {
        var result = NewBuilder(withConfig: false).Build();

        Assert.Null(result.Content);
        Assert.Contains(result.Issues, i => i.Kind == ContentIssueKind.RequiredMissing && i.Source == ContentRegistryBuilder.ConfigPath);
    }

    [Fact]
    public void Config_errors_become_issues_and_no_loaded_content()
    {
        var builder = NewBuilder(withConfig: false);
        builder.SetConfig(new ContentSource("config", "game_config.tres"), null, [new ConfigError("SkillSlotCount", "must be at least 1")]);

        var result = builder.Build();

        Assert.Null(result.Content);
        var issue = Assert.Single(result.Issues);
        Assert.Equal(ContentIssueKind.InvalidConfig, issue.Kind);
        Assert.Equal("SkillSlotCount: must be at least 1", issue.Message);
    }

    [Fact]
    public void Missing_required_content_means_no_loaded_content()
    {
        var builder = NewBuilder();
        builder.Require(ContentKey.Parse("item.apple"));

        var result = builder.Build();

        Assert.Null(result.Content);
        Assert.Contains(result.Issues, i => i.Kind == ContentIssueKind.RequiredMissing && i.Source == "item.apple");
    }

    [Fact]
    public void Required_content_that_exists_is_fine()
    {
        var builder = NewBuilder();
        builder.Add(Items, "apple.tres", new TestItem("item.apple"));
        builder.Require(ContentKey.Parse("item.apple"));

        Assert.NotNull(builder.Build().Content);
    }

    [Fact]
    public void Folders_sharing_a_prefix_are_rejected()
    {
        var builder = NewBuilder();
        builder.AddFolder(new ContentFolder("more_items", "item"));

        var result = builder.Build();

        Assert.Equal(2, result.Issues.Count(i => i.Kind == ContentIssueKind.DuplicateFolder));
    }

    [Fact]
    public void Folder_problems_are_fatal_even_when_the_items_are_fine()
    {
        var builder = NewBuilder();
        builder.AddFolder(new ContentFolder("more_items", "item"));
        builder.Add(Items, "apple.tres", new TestItem("item.apple"));

        Assert.Null(builder.Build().Content);
    }

    [Fact]
    public void A_folder_that_is_not_snake_case_is_invalid()
    {
        var builder = NewBuilder();
        builder.AddFolder(new ContentFolder("BadFolder", "bad"));

        var result = builder.Build();

        Assert.Null(result.Content);
        var issue = Assert.Single(result.Issues);
        Assert.Equal(ContentIssueKind.InvalidFolder, issue.Kind);
        Assert.Equal("BadFolder", issue.Source);
    }

    [Fact]
    public void Config_issues_name_the_source_that_was_given()
    {
        var builder = NewBuilder(withConfig: false);
        builder.SetConfig(new ContentSource("other", "settings.tres"), null, [new ConfigError("SkillSlotCount", "must be at least 1")]);

        var issue = Assert.Single(builder.Build().Issues);

        Assert.Equal("other/settings.tres", issue.Source);
    }

    [Fact]
    public void Issues_are_sorted_by_source_then_kind()
    {
        var builder = NewBuilder();
        builder.AddFailure(new ContentSource("parts", "z.tres"), ContentIssueKind.LoadFailed, "x");
        builder.AddFailure(new ContentSource("items", "b.tres"), ContentIssueKind.MappingFailed, "x");
        builder.AddFailure(new ContentSource("items", "b.tres"), ContentIssueKind.LoadFailed, "x");
        builder.AddFailure(new ContentSource("items", "a.tres"), ContentIssueKind.MappingFailed, "x");

        var result = builder.Build();

        Assert.Equal(
            [
                ("items/a.tres", ContentIssueKind.MappingFailed),
                ("items/b.tres", ContentIssueKind.LoadFailed),
                ("items/b.tres", ContentIssueKind.MappingFailed),
                ("parts/z.tres", ContentIssueKind.LoadFailed),
            ],
            result.Issues.Select(i => (i.Source, i.Kind)));
    }

    [Fact]
    public void Shuffled_insertion_order_gives_the_same_registry_and_issues()
    {
        var entries = new List<(ContentFolder Folder, string File, IContentDefinition Definition)>
        {
            (Items, "apple.tres", new TestItem("item.apple", "part.stem")),
            (Items, "pear.tres", new TestItem("item.pear", "item.apple")),
            (Items, "dup_a.tres", new TestItem("item.dup")),
            (Items, "dup_b.tres", new TestItem("item.dup")),
            (Items, "lost.tres", new TestItem("item.lost", "part.nowhere")),
            (Items, "chain.tres", new TestItem("item.chain", "item.lost")),
            (Items, "item_10.tres", new TestItem("item.item_10")),
            (Items, "item_9.tres", new TestItem("item.item_9")),
            (Items, "Bad.tres", new TestItem("item.bad")),
            (Parts, "stem.tres", new TestPart("part.stem")),
            (Parts, "wrong.tres", new TestItem("item.wrong")),
        };
        var expected = Describe(entries);

        for (ulong seed = 1; seed <= 20; seed++)
        {
            var shuffled = new List<(ContentFolder Folder, string File, IContentDefinition Definition)>(entries);
            Rng.For(new RunSeed(seed), "test.registry_order").Shuffle(shuffled);

            Assert.Equal(expected, Describe(shuffled));
        }
    }

    private static string Describe(List<(ContentFolder Folder, string File, IContentDefinition Definition)> entries)
    {
        var builder = NewBuilder();
        foreach (var (folder, file, definition) in entries)
        {
            builder.Add(folder, file, definition);
        }

        var result = builder.Build();
        var registry = result.Content!.Registry;
        return string.Join(
            "\n",
            [
                .. registry.Keys.Select(k => "key " + k),
                .. registry.All<TestItem>().Select(i => "item " + i.Id),
                .. result.Issues.Select(i => $"{i.Severity}|{i.Kind}|{i.Source}|{i.Message}"),
            ]);
    }

    private sealed class BadKeyItem : IContentDefinition
    {
        public ContentKey Key => default;

        public void CollectReferences(ICollection<ContentKey> references)
        {
        }
    }
    [Fact]
    public void Content_the_config_does_not_allow_is_rejected_and_so_is_content_that_references_it()
    {
        var builder = NewBuilder();
        builder.Add(Items, "fine.tres", new PercentItem("item.fine", 0.5f));
        builder.Add(Items, "wild.tres", new PercentItem("item.wild", -50f));
        builder.Add(Parts, "stem.tres", new TestPart("part.stem", "item.wild"));

        var result = builder.Build();

        Assert.NotNull(result.Content);
        Assert.Equal(1, result.Content.Registry.Count);
        var outside = Assert.Single(result.Issues, i => i.Kind == ContentIssueKind.OutsideConfig);
        Assert.Equal("percent out of range", outside.Message);
        Assert.Contains(result.Issues, i => i.Kind == ContentIssueKind.DependsOnInvalid);
        Assert.DoesNotContain(result.Issues, i => i.Message.Contains("item.fine", StringComparison.Ordinal));
    }

    [Fact]
    public void Content_within_the_config_loads()
    {
        var builder = NewBuilder();
        builder.Add(Items, "fine.tres", new PercentItem("item.fine", 0.5f));

        var result = builder.Build();

        Assert.Empty(result.Issues);
        Assert.NotNull(result.Content);
    }
}

public class StatContentBuilderTests
{
    private static readonly ContentFolder Stats = new("stats", "stat");

    private static ContentRegistryBuilder NewBuilder()
    {
        var builder = new ContentRegistryBuilder();
        builder.AddFolder(Stats);
        builder.SetConfig(new ContentSource("config", "game_config.tres"), GameConfig.ForTests, []);
        return builder;
    }

    private static StatDefinition Stat(string id) => new(StatId.Parse(id), 10, 0, 100);

    [Fact]
    public void Stats_register_and_are_found_by_stat_id()
    {
        var builder = NewBuilder();
        builder.Add(Stats, "power.tres", Stat("stat.power"));

        var result = builder.Build();

        Assert.Empty(result.Issues);
        Assert.True(result.Content!.Registry.TryGet(StatId.Parse("stat.power"), out var found));
        Assert.Equal(100, found.Max);
    }

    [Fact]
    public void A_stat_in_the_wrong_folder_is_rejected()
    {
        var builder = NewBuilder();
        builder.AddFolder(new ContentFolder("items", "item"));
        builder.Add(new ContentFolder("items", "item"), "power.tres", Stat("stat.power"));

        var result = builder.Build();

        Assert.Contains(ContentIssueKind.WrongFolder, result.Issues.Select(i => i.Kind));
    }

    [Fact]
    public void Duplicate_stat_ids_are_both_rejected()
    {
        var builder = NewBuilder();
        builder.Add(Stats, "power.tres", Stat("stat.power"));
        builder.Add(Stats, "power_copy.tres", Stat("stat.power"));

        var result = builder.Build();

        Assert.Equal(2, result.Issues.Count(i => i.Kind == ContentIssueKind.DuplicateId));
        Assert.False(result.Content!.Registry.TryGet(StatId.Parse("stat.power"), out _));
    }

    [Fact]
    public void A_missing_required_stat_fails_loading()
    {
        var builder = NewBuilder();
        builder.Require(CoreStats.MaxHealth.Key);

        var result = builder.Build();

        Assert.Null(result.Content);
        Assert.Contains(ContentIssueKind.RequiredMissing, result.Issues.Select(i => i.Kind));
    }

}
