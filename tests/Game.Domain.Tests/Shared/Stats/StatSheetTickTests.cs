using Game.Domain.Shared.Stats;
using static Game.Domain.Tests.Shared.Stats.StatTestData;

namespace Game.Domain.Tests.Shared.Stats;

public class StatSheetTickTests
{
    [Fact]
    public void A_timed_grant_expires_exactly_when_its_duration_has_passed()
    {
        // Binary-exact steps (0.5, 0.25) so the boundary is exact.
        var sheet = Sheet(powerBase: 100);
        var timed = sheet.AddGrant(SourceKind.Timed, Haste, [Flat(10)], duration: 1f);

        Assert.Empty(sheet.Tick(0.5f));
        Assert.Equal(0.5f, sheet.RemainingDuration(timed));
        Assert.Empty(sheet.Tick(0.25f));
        Assert.Equal(110f, sheet.Value(Power));

        var expired = sheet.Tick(0.25f);

        Assert.Equal([timed], expired);
        Assert.False(sheet.HasSource(timed));
        Assert.Equal(100f, sheet.Value(Power));
        Assert.Null(sheet.RemainingDuration(timed));
    }

    [Fact]
    public void Overshooting_the_duration_expires_the_grant()
    {
        var sheet = Sheet();
        var timed = sheet.AddGrant(SourceKind.Timed, Haste, [Flat(10)], duration: 1f);

        Assert.Equal([timed], sheet.Tick(5f));
    }

    [Fact]
    public void A_zero_tick_changes_nothing()
    {
        var sheet = Sheet();
        var timed = sheet.AddGrant(SourceKind.Timed, Haste, [Flat(10)], duration: 1f);

        Assert.Empty(sheet.Tick(0f));
        Assert.Equal(1f, sheet.RemainingDuration(timed));
    }

    [Fact]
    public void A_timed_child_expires_while_its_parent_stays()
    {
        var sheet = Sheet(powerBase: 100);
        var parent = sheet.AddGrant(SourceKind.RunEffect, FireOnHit, [Flat(1)]);
        var child = sheet.AddGrant(SourceKind.Timed, Haste, [PercentAdd(0.5f)], parent: parent, duration: 2f);
        Assert.Equal(151.5f, sheet.Value(Power), 4);

        var expired = sheet.Tick(2f);

        Assert.Equal([child], expired);
        Assert.True(sheet.HasSource(parent));
        Assert.Equal(101f, sheet.Value(Power));
    }

    [Fact]
    public void An_expiring_timed_parent_removes_its_children()
    {
        var sheet = Sheet(powerBase: 100);
        var parent = sheet.AddGrant(SourceKind.Timed, Haste, [Flat(1)], duration: 1f);
        var child = sheet.AddGrant(SourceKind.Effect, FireOnHit, [Flat(10)], parent: parent);
        var timedChild = sheet.AddGrant(SourceKind.Timed, Haste, [Flat(100)], parent: parent, duration: 1f);

        var expired = sheet.Tick(1f);

        Assert.Equal([parent, timedChild], expired);
        Assert.False(sheet.HasSource(child));
        Assert.Equal(0, sheet.GrantCount);
        Assert.Equal(100f, sheet.Value(Power));
    }

    [Fact]
    public void Untimed_grants_are_not_affected_by_ticks()
    {
        var sheet = Sheet();
        var item = sheet.AddGrant(SourceKind.Item, Sword, [Flat(1)]);

        Assert.Empty(sheet.Tick(1_000f));
        Assert.True(sheet.HasSource(item));
        Assert.Null(sheet.RemainingDuration(item));
    }

    [Fact]
    public void Negative_or_non_finite_deltas_are_rejected()
    {
        var sheet = Sheet();

        _ = Assert.Throws<ArgumentOutOfRangeException>(() => sheet.Tick(-0.1f));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => sheet.Tick(float.NaN));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => sheet.Tick(float.PositiveInfinity));
    }

    [Fact]
    public void Float_steps_expire_a_grant_on_the_expected_tick()
    {
        var sheet = Sheet();
        var short03 = sheet.AddGrant(SourceKind.Timed, Haste, [Flat(1)], duration: 0.3f);
        var full = sheet.AddGrant(SourceKind.Timed, FireOnHitAsTimed, [Flat(1)], duration: 1.0f);

        var ticksTo03 = TicksUntilExpired(sheet, short03);
        var ticksTo10 = TicksUntilExpired(sheet, full);

        Assert.Equal(3, ticksTo03);
        Assert.Equal(10 - 3, ticksTo10);
    }

    private static int TicksUntilExpired(StatSheet sheet, ModifierSource source)
    {
        var ticks = 0;
        while (sheet.HasSource(source))
        {
            _ = sheet.Tick(0.1f);
            ticks++;
        }

        return ticks;
    }

    [Fact]
    public void Refresh_keeps_the_longer_remaining_time_and_the_same_instance()
    {
        var changes = new List<StatValueChange>();
        var sheet = Sheet(onValueChanged: changes.Add);
        var timed = sheet.AddGrant(SourceKind.Timed, Haste, [Flat(10)], duration: 2f);
        changes.Clear();
        _ = sheet.Tick(1.5f);

        Assert.True(sheet.Refresh(timed, 1f));
        Assert.Equal(1f, sheet.RemainingDuration(timed));
        Assert.True(sheet.Refresh(timed, 0.25f));
        Assert.Equal(1f, sheet.RemainingDuration(timed));
        Assert.Equal(1, sheet.GrantCount);
        Assert.Empty(changes);
    }

    [Fact]
    public void Refresh_reports_unknown_grants_and_rejects_untimed_ones_and_bad_durations()
    {
        var sheet = Sheet();
        var item = sheet.AddGrant(SourceKind.Item, Sword, [Flat(1)]);
        var timed = sheet.AddGrant(SourceKind.Timed, Haste, [Flat(1)], duration: 1f);
        _ = sheet.RemoveBySource(timed);

        Assert.False(sheet.Refresh(timed, 1f));
        _ = Assert.Throws<InvalidOperationException>(() => sheet.Refresh(item, 1f));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => sheet.Refresh(item, 0f));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => sheet.Refresh(item, float.NaN));
    }

    [Fact]
    public void A_timed_grant_whose_parent_was_removed_manually_is_gone_and_never_expires_later()
    {
        var sheet = Sheet();
        var parent = sheet.AddGrant(SourceKind.RunEffect, FireOnHit, [Flat(1)]);
        var child = sheet.AddGrant(SourceKind.Timed, Haste, [Flat(5)], parent: parent, duration: 1f);

        _ = sheet.RemoveBySource(parent);

        Assert.False(sheet.HasSource(child));
        Assert.Empty(sheet.Tick(5f));
        Assert.Equal(0, sheet.GrantCount);
    }
}
