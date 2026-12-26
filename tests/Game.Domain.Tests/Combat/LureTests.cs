using System.Numerics;
using Game.Domain.Combat;
using Game.Domain.Combat.Contracts;
using Game.Domain.Shared;
using Game.Domain.Shared.Stats;
using Game.Domain.Tests.Combat.Enemies;
using static Game.Domain.Tests.Combat.CombatTestData;

namespace Game.Domain.Tests.Combat;

public sealed class LureTests
{
    private const float Frame = 1f / 60f;
    private static readonly Vector2 Origin = new(1f, 2f);

    private static Lure NewLure(Combatant? holder = null) => new(holder ?? Player(), "cat");

    // Holds for `seconds` in frames; returns how many frames it shone.
    private static int Hold(Lure lure, float seconds, bool held = true)
    {
        var shone = 0;
        for (var t = 0f; t < seconds - (Frame / 2); t += Frame)
        {
            shone += lure.Step(Frame, held, Origin, Origin + Vector2.UnitX) ? 1 : 0;
        }

        return shone;
    }

    [Fact]
    public void It_starts_full_and_dark()
    {
        var lure = NewLure();

        Assert.Equal(1f, lure.Charge);
        Assert.False(lure.IsShining);
        Assert.False(lure.IsLocked);
    }

    [Fact]
    public void A_fresh_lure_left_dark_stays_full()
    {
        var lure = NewLure();

        Hold(lure, 1f, held: false);

        Assert.Equal(1f, lure.Charge);
    }

    [Fact]
    public void Holding_drains_a_full_battery_in_battery_seconds_then_locks()
    {
        var lure = NewLure();

        Assert.Equal((int)Math.Round(LureBatterySeconds / 2 / Frame), Hold(lure, LureBatterySeconds / 2));
        Assert.Equal(0.5f, lure.Charge, 3);
        Hold(lure, (LureBatterySeconds / 2) + Frame); // one frame spare for float rounding

        Assert.Equal(0f, lure.Charge);
        Assert.True(lure.IsLocked);
        Assert.False(lure.Step(Frame, true, Origin, Origin), "It doesn't shine while locked, even held.");
    }

    [Fact]
    public void Releasing_refills_only_after_the_delay_at_the_refill_rate()
    {
        var lure = NewLure();
        Hold(lure, 2f);
        var drained = lure.Charge;

        Hold(lure, LureRefillDelay, held: false);
        Assert.Equal(drained, lure.Charge, 4);

        Hold(lure, 0.5f, held: false);
        Assert.Equal(drained + (0.5f * LureRefillRate), lure.Charge, 3);
    }

    [Fact]
    public void A_frame_that_crosses_the_delay_refills_only_the_part_past_it()
    {
        var lure = NewLure();
        Hold(lure, 2f);
        var drained = lure.Charge;

        lure.Step(LureRefillDelay + 0.2f, false, Origin, Origin);

        Assert.Equal(drained + (0.2f * LureRefillRate), lure.Charge, 4);
    }

    [Fact]
    public void Shining_again_restarts_the_delay()
    {
        var lure = NewLure();
        Hold(lure, 1f);
        Hold(lure, LureRefillDelay - 0.1f, held: false);
        Hold(lure, Frame);
        var charge = lure.Charge;

        Hold(lure, LureRefillDelay - 0.1f, held: false);

        Assert.Equal(charge, lure.Charge, 4);
    }

    [Fact]
    public void The_battery_never_refills_past_full()
    {
        var lure = NewLure();
        Hold(lure, Frame);

        lure.Step(100f, false, Origin, Origin);

        Assert.Equal(1f, lure.Charge);
    }

    [Fact]
    public void An_empty_battery_unlocks_at_the_restart_share()
    {
        var lure = NewLure();
        Hold(lure, LureBatterySeconds + Frame);
        Assert.True(lure.IsLocked);

        var toRestart = LureRefillDelay + (LureRestartFraction / LureRefillRate);
        Hold(lure, toRestart - 0.05f, held: false);
        Assert.True(lure.IsLocked);

        Hold(lure, 0.1f, held: false);
        Assert.False(lure.IsLocked);
        Assert.True(lure.Step(Frame, true, Origin, Origin));
    }

    [Fact]
    public void Holding_through_a_lock_neither_shines_nor_refills_until_let_go()
    {
        var lure = NewLure();
        Hold(lure, LureBatterySeconds + Frame);
        Assert.True(lure.IsLocked);

        Assert.Equal(0, Hold(lure, 5f));
        Assert.Equal(0f, lure.Charge);
        Assert.True(lure.IsLocked);

        Hold(lure, LureRefillDelay + (LureRestartFraction / LureRefillRate) + 0.05f, held: false);
        Assert.False(lure.IsLocked);
        Assert.True(lure.Step(Frame, true, Origin, Origin));
    }

    [Fact]
    public void A_dead_holder_doesnt_shine()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out var holder, out _);
        _ = fixture.Encounter.ResolveHit(EnemyId, PlayerId, new Hit(Team.Enemy, 10_000));
        Assert.True(holder.IsDead);
        var lure = NewLure(holder);

        Assert.False(lure.Step(Frame, true, Origin, Origin));
    }

    [Fact]
    public void The_point_follows_the_aim_within_range()
    {
        var lure = NewLure();

        lure.Step(Frame, true, Origin, Origin + new Vector2(3f, 4f));

        Assert.Equal(Origin + new Vector2(3f, 4f), lure.Point);
    }

    [Fact]
    public void An_aim_past_the_range_is_pulled_in_to_the_range()
    {
        var lure = NewLure();

        lure.Step(Frame, true, Origin, Origin + new Vector2(30f, 40f));

        Assert.Equal(LureRange, Vector2.Distance(Origin, lure.Point), 4);
        Assert.Equal(Vector2.Normalize(new Vector2(3f, 4f)), Vector2.Normalize(lure.Point - Origin));
    }

    [Fact]
    public void Range_and_battery_are_stats_so_modifiers_change_them()
    {
        var holder = Player();
        holder.Stats.AddGrant(SourceKind.Timed, ContentKey.Parse("skill.test"), [new Modifier(CoreStats.LureRange, ModifierOp.Flat, 5), new Modifier(CoreStats.LureBatterySeconds, ModifierOp.Flat, LureBatterySeconds)], null, 100);
        var lure = NewLure(holder);

        lure.Step(Frame, true, Origin, Origin + new Vector2(100f, 0f));
        Assert.Equal(LureRange + 5, Vector2.Distance(Origin, lure.Point), 4);

        Hold(lure, LureBatterySeconds - Frame);
        Assert.Equal(0.5f, lure.Charge, 3);
    }

    [Fact]
    public void A_tagged_enemy_inside_the_chase_radius_is_pulled_to_the_point_with_the_distract_time()
    {
        var lure = NewLure();
        lure.Step(Frame, true, Origin, Origin + new Vector2(5f, 0f));

        Assert.True(lure.TryPull(EnemyTestData.Pouncer(), lure.Point + new Vector2(0f, LureChaseRadius - 0.01f), out var pull));
        Assert.Equal(lure.Point, pull.Point);
        Assert.Equal(LureDistractSeconds, pull.DistractSeconds);
    }

    [Fact]
    public void An_enemy_outside_the_radius_an_untagged_one_or_a_dark_lure_isnt_pulled()
    {
        var lure = NewLure();
        Assert.False(lure.TryPull(EnemyTestData.Pouncer(), Origin, out _), "Dark: no pull.");

        lure.Step(Frame, true, Origin, Origin);
        Assert.False(lure.TryPull(EnemyTestData.Pouncer(), Origin + new Vector2(LureChaseRadius + 0.01f, 0f), out _));
        Assert.False(lure.TryPull(EnemyTestData.Enemy(), Origin, out _), "No tag: ignores it.");

        lure.Step(Frame, false, Origin, Origin);
        Assert.False(lure.TryPull(EnemyTestData.Pouncer(), Origin, out _), "Released: no pull.");
    }

    [Fact]
    public void The_holder_needs_the_lure_stats_and_the_lure_a_tag()
    {
        var bare = new Combatant(PlayerId, Team.Player, Definitions().Where(d => d.Id != CoreStats.LureRange));

        Assert.Throws<ArgumentException>(() => new Lure(bare, "cat"));
        Assert.Throws<ArgumentException>(() => new Lure(Player(), ""));
        Assert.Throws<ArgumentOutOfRangeException>(() => NewLure().Step(-1f, true, Origin, Origin));
    }
}
