using Game.Domain.Content;
using Game.Domain.Shared;
using Game.Domain.Shared.Config;
using Game.Domain.Shared.Random;

namespace Game.Domain.Tests.Content;

public class ContentRegistryTests
{
    private static readonly ContentFolder Items = new("items", "item");

    private static ContentRegistry Registry(IEnumerable<string> ids)
    {
        var builder = new ContentRegistryBuilder();
        builder.AddFolder(Items);
        builder.SetConfig(new ContentSource("config", "game_config.tres"), GameConfig.ForTests, []);
        foreach (var id in ids)
        {
            builder.Add(Items, id["item.".Length..] + ".tres", new TestItem(id));
        }

        return builder.Build().Content!.Registry;
    }

    [Fact]
    public void All_is_sorted_by_id_ordinally()
    {
        var registry = Registry(["item.b", "item.a2", "item.a_x", "item.a10", "item.ab"]);

        Assert.Equal(["item.a10", "item.a2", "item.a_x", "item.ab", "item.b"], registry.All<TestItem>().Select(i => i.Id));
        Assert.Equal(["item.a10", "item.a2", "item.a_x", "item.ab", "item.b"], registry.Keys.Select(k => k.ToString()));
    }

    [Fact]
    public void TryGet_is_false_for_unknown_and_default_ids()
    {
        var registry = Registry(["item.apple"]);

        Assert.False(registry.TryGet(ContentId<TestItem>.Parse("item.pear"), out var pear));
        Assert.Null(pear);
        Assert.False(registry.TryGet(default(ContentId<TestItem>), out _));
        Assert.False(registry.TryGet(ContentId<TestPart>.Parse("part.apple"), out _));
        Assert.False(registry.Contains(default));
        Assert.True(registry.Contains(ContentKey.Parse("item.apple")));
    }

    [Fact]
    public void Get_throws_KeyNotFoundException_for_unknown_ids()
    {
        var registry = Registry(["item.apple"]);

        Assert.Equal("item.apple", registry.Get(ContentId<TestItem>.Parse("item.apple")).Id);
        Assert.Throws<KeyNotFoundException>(() => registry.Get(ContentId<TestItem>.Parse("item.pear")));
    }

    [Fact]
    public void All_of_an_unregistered_type_is_empty()
    {
        Assert.Empty(Registry(["item.apple"]).All<TestPart>());
        Assert.Empty(ContentRegistry.Empty.All<TestItem>());
        Assert.Equal(0, ContentRegistry.Empty.Count);
    }

    [Fact]
    public void All_returns_the_same_list_on_every_call()
    {
        var registry = Registry(["item.apple"]);

        Assert.Same(registry.All<TestItem>(), registry.All<TestItem>());
    }

    [Fact]
    public void Seeded_pick_over_All_is_stable_across_insertion_orders()
    {
        var ids = Enumerable.Range(0, 30).Select(i => $"item.thing_{i}").ToList();
        var expected = Picks(Registry(ids));

        for (ulong seed = 1; seed <= 10; seed++)
        {
            var shuffled = new List<string>(ids);
            Rng.For(new RunSeed(seed), "test.registry_shuffle").Shuffle(shuffled);

            Assert.Equal(expected, Picks(Registry(shuffled)));
        }
    }

    private static List<string> Picks(ContentRegistry registry)
    {
        var entries = registry.All<TestItem>().Select(i => new WeightedEntry<TestItem>(i.Id, 1 + (i.Id.Length % 3), i)).ToList();
        var rng = Rng.For(new RunSeed(42), "test.registry_pick");
        return [.. Enumerable.Range(0, 20).Select(_ => rng.PickWeighted(entries).Id)];
    }
}
