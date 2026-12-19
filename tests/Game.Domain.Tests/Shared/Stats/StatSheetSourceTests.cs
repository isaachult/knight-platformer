using Game.Domain.Shared.Stats;
using static Game.Domain.Tests.Shared.Stats.StatTestData;

namespace Game.Domain.Tests.Shared.Stats;

public class StatSheetSourceTests
{
    [Fact]
    public void Every_grant_gets_a_unique_instance()
    {
        var sheet = Sheet();

        var first = sheet.AddGrant(SourceKind.RunEffect, FireOnHit, [Flat(10)]);
        var second = sheet.AddGrant(SourceKind.RunEffect, FireOnHit, [Flat(10)]);

        Assert.NotEqual(first, second);
        Assert.Equal(first.Kind, second.Kind);
        Assert.Equal(first.Id, second.Id);
        Assert.NotEqual(first.Instance, second.Instance);
    }

    [Fact]
    public void Two_copies_of_one_source_are_removed_one_at_a_time()
    {
        var sheet = Sheet(powerBase: 100);
        var first = sheet.AddGrant(SourceKind.RunEffect, FireOnHit, [Flat(10)]);
        var second = sheet.AddGrant(SourceKind.RunEffect, FireOnHit, [Flat(10)]);
        Assert.Equal(120f, sheet.Value(Power));

        Assert.True(sheet.RemoveBySource(first));
        Assert.Equal(110f, sheet.Value(Power));
        Assert.False(sheet.HasSource(first));
        Assert.True(sheet.HasSource(second));

        Assert.True(sheet.RemoveBySource(second));
        Assert.Equal(100f, sheet.Value(Power));
    }

    [Fact]
    public void Removing_an_unknown_or_already_removed_source_returns_false()
    {
        var sheet = Sheet();
        var grant = sheet.AddGrant(SourceKind.Item, Sword, [Flat(1)]);

        Assert.True(sheet.RemoveBySource(grant));
        Assert.False(sheet.RemoveBySource(grant));
        Assert.False(sheet.RemoveBySource(new ModifierSource(SourceKind.Item, Sword, 999)));
    }

    [Fact]
    public void Instances_are_never_reused_after_removal()
    {
        var sheet = Sheet();
        var first = sheet.AddGrant(SourceKind.Item, Sword, [Flat(1)]);
        _ = sheet.RemoveBySource(first);

        var next = sheet.AddGrant(SourceKind.Item, Sword, [Flat(1)]);

        Assert.NotEqual(first.Instance, next.Instance);
    }

    [Fact]
    public void Removing_a_parent_removes_its_children_recursively()
    {
        var sheet = Sheet(powerBase: 100);
        var parent = sheet.AddGrant(SourceKind.RunEffect, FireOnHit, [Flat(1)]);
        var child = sheet.AddGrant(SourceKind.Effect, FireOnHit, [Flat(10)], parent: parent);
        var grandchild = sheet.AddGrant(SourceKind.Timed, Haste, [Flat(100)], parent: child, duration: 5);
        var unrelated = sheet.AddGrant(SourceKind.Item, Sword, [Flat(1_000)]);
        Assert.Equal(1_211f, sheet.Value(Power));

        Assert.True(sheet.RemoveBySource(parent));

        Assert.False(sheet.HasSource(child));
        Assert.False(sheet.HasSource(grandchild));
        Assert.True(sheet.HasSource(unrelated));
        Assert.Equal(1_100f, sheet.Value(Power));
        Assert.Equal(1, sheet.GrantCount);
    }

    [Fact]
    public void Removing_a_child_keeps_the_parent()
    {
        var sheet = Sheet(powerBase: 100);
        var parent = sheet.AddGrant(SourceKind.RunEffect, FireOnHit, [Flat(1)]);
        var child = sheet.AddGrant(SourceKind.Effect, FireOnHit, [Flat(10)], parent: parent);

        Assert.True(sheet.RemoveBySource(child));
        Assert.True(sheet.HasSource(parent));
        Assert.Equal(101f, sheet.Value(Power));

        // The parent no longer lists the removed child.
        Assert.True(sheet.RemoveBySource(parent));
        Assert.Equal(0, sheet.GrantCount);
    }

    [Fact]
    public void A_grant_may_have_no_modifiers_and_only_parent_others()
    {
        var sheet = Sheet(powerBase: 100);
        var parent = sheet.AddGrant(SourceKind.RunEffect, FireOnHit, []);
        _ = sheet.AddGrant(SourceKind.Effect, FireOnHit, [Flat(5)], parent: parent);

        Assert.Equal(105f, sheet.Value(Power));
        _ = sheet.RemoveBySource(parent);
        Assert.Equal(100f, sheet.Value(Power));
    }

    [Fact]
    public void Invalid_grants_are_rejected_and_change_nothing()
    {
        var sheet = Sheet();
        var missingParent = new ModifierSource(SourceKind.RunEffect, FireOnHit, 42);

        _ = Assert.Throws<ArgumentException>(() => sheet.AddGrant(SourceKind.Effect, FireOnHit, [Flat(1)], parent: missingParent));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => sheet.AddGrant(SourceKind.None, FireOnHit, [Flat(1)]));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => sheet.AddGrant((SourceKind)99, FireOnHit, [Flat(1)]));
        _ = Assert.Throws<ArgumentException>(() => sheet.AddGrant(SourceKind.Item, default, [Flat(1)]));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => sheet.AddGrant(SourceKind.Timed, Haste, [Flat(1)]));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => sheet.AddGrant(SourceKind.Timed, Haste, [Flat(1)], duration: 0));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => sheet.AddGrant(SourceKind.Timed, Haste, [Flat(1)], duration: float.NaN));
        _ = Assert.Throws<ArgumentException>(() => sheet.AddGrant(SourceKind.Item, Sword, [Flat(1)], duration: 3));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => sheet.AddGrant(SourceKind.Item, Sword, [Flat(float.PositiveInfinity)]));

        Assert.Equal(0, sheet.GrantCount);
        Assert.Equal(100f, sheet.Value(Power));
    }

    [Fact]
    public void Value_changes_are_reported_once_per_changed_stat_in_id_order()
    {
        var changes = new List<StatValueChange>();
        var sheet = Sheet(powerBase: 100, onValueChanged: changes.Add);

        var grant = sheet.AddGrant(SourceKind.Item, Sword, [Flat(10, Speed), Flat(5), Flat(5), Flat(0, CoreStats.MaxHealth)]);

        // max_health didn't change (flat 0), so only power and speed are reported, sorted by ID.
        Assert.Equal(
            [new StatValueChange(Power, 100, 110), new StatValueChange(Speed, 10, 20)],
            changes);

        changes.Clear();
        _ = sheet.RemoveBySource(grant);
        Assert.Equal(
            [new StatValueChange(Power, 110, 100), new StatValueChange(Speed, 20, 10)],
            changes);
    }

    [Fact]
    public void Max_health_drops_and_rises_are_reported_for_the_combatant_to_apply()
    {
        var changes = new List<StatValueChange>();
        var sheet = Sheet(onValueChanged: changes.Add);

        var curse = sheet.AddGrant(SourceKind.Status, Haste, [PercentAdd(-0.5f, CoreStats.MaxHealth)]);
        _ = sheet.RemoveBySource(curse);

        Assert.Equal(
            [new StatValueChange(CoreStats.MaxHealth, 50, 25), new StatValueChange(CoreStats.MaxHealth, 25, 50)],
            changes);
    }

    [Fact]
    public void Changes_hidden_by_clamping_are_not_reported()
    {
        var changes = new List<StatValueChange>();
        var sheet = Sheet(powerBase: 100, max: 100, onValueChanged: changes.Add);

        _ = sheet.AddGrant(SourceKind.Item, Sword, [Flat(50)]);

        Assert.Empty(changes);
    }
}
