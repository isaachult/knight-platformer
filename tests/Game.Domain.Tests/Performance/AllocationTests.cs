using Game.Domain.Combat;
using Game.Domain.Combat.Contracts;
using Game.Domain.Combat.Effects;
using Game.Domain.Combat.Enemies;
using Game.Domain.Combat.Weapons;
using Game.Domain.Shared.Config;
using Game.Domain.Shared.Events;
using Game.Domain.Shared.Stats;
using Game.Domain.Tests.Combat;
using Game.Domain.Tests.Fakes;
using Game.Domain.Tests.Shared.Events;
using static Game.Domain.Tests.Shared.Stats.StatTestData;

namespace Game.Domain.Tests.Performance;

/// <summary>Per-frame code allocates nothing in steady state (decision 0011).</summary>
public class AllocationTests
{
    private const int Warmup = 20;

    [Fact]
    public void Reading_a_stat_with_modifiers_allocates_nothing()
    {
        var sheet = Sheet();
        _ = sheet.AddGrant(SourceKind.Item, Sword, [Flat(10), PercentAdd(0.5f), PercentMult(0.2f)]);
        _ = sheet.AddGrant(SourceKind.Timed, Haste, [Flat(5, Speed)], duration: 1_000f);
        var sum = 0f;
        Action read = () => sum += sheet.Value(Power) + sheet.Value(Speed) + sheet.Value(CoreStats.MaxHealth);

        Assert.Equal(0, Allocations.Measure(read, Warmup));
        Assert.True(sum > 0);
    }

    [Fact]
    public void Ticking_a_sheet_with_nothing_expiring_allocates_nothing()
    {
        var sheet = Sheet();
        _ = sheet.AddGrant(SourceKind.Timed, Haste, [Flat(5)], duration: 1_000_000f);
        _ = sheet.AddGrant(SourceKind.Timed, FireOnHitAsTimed, [Flat(5)], duration: 1_000_000f);
        _ = sheet.AddGrant(SourceKind.Item, Sword, [Flat(10)]);
        var expiredCount = 0;
        Action tick = () => expiredCount += sheet.Tick(0.016f).Count;

        Assert.Equal(0, Allocations.Measure(tick, Warmup));
        Assert.Equal(0, expiredCount);
    }

    [Fact]
    public void Ticking_a_sheet_with_no_grants_allocates_nothing()
    {
        var sheet = Sheet();
        Action tick = () => _ = sheet.Tick(0.016f);

        Assert.Equal(0, Allocations.Measure(tick, Warmup));
    }

    [Fact]
    public void Reading_the_stat_list_allocates_nothing()
    {
        var sheet = Sheet();
        var count = 0;
        Action read = () => count += sheet.StatIds.Count;

        Assert.Equal(0, Allocations.Measure(read, Warmup));
        Assert.Equal(3 * (Warmup + 1000), count);
    }

    [Fact]
    public void Publishing_with_no_subscribers_allocates_nothing()
    {
        var bus = new EventBus(new EventBusOptions { IsDebug = false }, new RecordingGameLog());
        var domainEvent = new Pinged("a");
        Action publish = () => bus.Publish(domainEvent);

        Assert.Equal(0, Allocations.Measure(publish, Warmup));
    }

    [Fact]
    public void Publishing_to_subscribers_allocates_nothing()
    {
        var bus = new EventBus(new EventBusOptions { IsDebug = false }, new RecordingGameLog());
        var received = 0;
        using var first = bus.Subscribe<Pinged>(_ => received++);
        using var second = bus.Subscribe<Pinged>(_ => received++);
        var domainEvent = new Pinged("a");
        Action publish = () => bus.Publish(domainEvent);

        Assert.Equal(0, Allocations.Measure(publish, Warmup));
        Assert.Equal(2 * (Warmup + 1000), received);
    }

    [Fact]
    public void Ticking_an_idle_encounter_allocates_nothing()
    {
        var encounter = new Encounter(GameConfig.ForTests, new EventBus(new EventBusOptions { IsDebug = false }, new RecordingGameLog()));
        encounter.Add(CombatTestData.Player());
        encounter.Add(CombatTestData.Enemy());
        Action tick = () => encounter.Tick(0.016f);

        Assert.Equal(0, Allocations.Measure(tick, Warmup));
    }

    [Fact]
    public void Ticking_an_encounter_with_timers_and_regen_running_allocates_nothing()
    {
        var encounter = new Encounter(GameConfig.ForTests, new EventBus(new EventBusOptions { IsDebug = false }, new RecordingGameLog()));
        var player = CombatTestData.Player(new Dictionary<StatId, float> { [CoreStats.MaxStamina] = 1_000, [CoreStats.StaminaRegenDelay] = 0 });
        encounter.Add(player);
        encounter.Add(CombatTestData.Enemy());
        Assert.True(encounter.TryStartDodge(CombatTestData.PlayerId));
        _ = encounter.ResolveHit(CombatTestData.PlayerId, CombatTestData.EnemyId, new Hit(Team.Player, 1));
        encounter.Tick(0f);

        // Tiny steps keep the dodge, the invulnerability and regen all running through the measurement.
        Action tick = () => encounter.Tick(0.000_01f);

        Assert.Equal(0, Allocations.Measure(tick, Warmup));
        Assert.True(player.IsDodging);
        Assert.True(player.Stamina > 1_000 - CombatTestData.DodgeCost);
    }

    [Fact]
    public void The_measurement_sees_allocations()
    {
        var sink = new List<object>();
        Action allocate = () => sink.Add(new object());

        Assert.True(Allocations.Measure(allocate) > 0);
    }

    [Fact]
    public void Running_a_weapon_combo_allocates_nothing()
    {
        var attack = new AttackSequence(Combat.Weapons.WeaponTestData.Weapon(), _ => true);
        var frame = 0;
        Action tick = () =>
        {
            if (frame++ % 7 == 0)
            {
                attack.Press(frame % 21 == 0 ? AttackKind.Heavy : AttackKind.Light);
            }

            attack.Tick(1f / 60f);
        };

        Assert.Equal(0, Allocations.Measure(tick, Warmup));
        Assert.True(attack.SwingNumber > 0);
    }

    [Fact]
    public void Running_an_enemy_brain_allocates_nothing()
    {
        var brain = new EnemyBrain(Combat.Enemies.EnemyTestData.Enemy(), _ => true);
        var position = System.Numerics.Vector2.Zero;
        var frame = 0;
        Action step = () =>
        {
            System.Numerics.Vector2? target = frame++ % 50 == 0 ? null : new System.Numerics.Vector2(1.5f, 0);
            brain.Step(1f / 60f, position, target);
        };

        Assert.Equal(0, Allocations.Measure(step, Warmup));
        Assert.True(brain.SwingNumber > 0);
    }

    [Fact]
    public void Running_ranged_pounce_and_lured_brains_allocates_nothing()
    {
        var ranged = new EnemyBrain(Combat.Enemies.EnemyTestData.Ranged(), _ => true);
        var pouncer = new EnemyBrain(Combat.Enemies.EnemyTestData.Pouncer(), _ => true);
        var position = System.Numerics.Vector2.Zero;
        var frame = 0;
        Action step = () =>
        {
            var lured = frame++ % 40 < 10;
            LurePull? lure = lured ? new LurePull(new System.Numerics.Vector2(-3, 0), 0.1f) : null;
            ranged.Step(1f / 60f, position, new System.Numerics.Vector2(frame % 2 == 0 ? 2f : 6f, 0), lure);
            pouncer.Step(1f / 60f, position, new System.Numerics.Vector2(0, 3.5f), lure);
            _ = pouncer.LeapSpeed;
            _ = Combat.Enemies.EnemyTestData.PouncerDefinition.HasTag("cat");
        };

        Assert.Equal(0, Allocations.Measure(step, Warmup));
        Assert.True(pouncer.SwingNumber > 0);
    }

    [Fact]
    public void Running_effects_that_change_nothing_allocates_nothing()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out _);
        Assert.True(EffectList.TryCreate(
            [new HealEffect(10), new RestoreStaminaEffect(5), new DealDamageEffect(5)], "test", out var effects, out _));
        // Full health and stamina, and the target isn't in the encounter: nothing happens.
        var context = new EffectContext(CombatTestData.PlayerId, Team.Player, default, CombatTestData.SecondEnemyId, default, default);
        var landed = 0;
        Action run = () => landed += fixture.Encounter.ApplyEffects(effects, context).Hit.Landed ? 1 : 0;

        Assert.Equal(0, Allocations.Measure(run, Warmup));
        Assert.Equal(0, landed);
    }

    [Fact]
    public void Using_heal_charges_allocates_nothing_until_a_use_heals()
    {
        var player = Combat.CombatTestData.Player();
        var charges = new HealCharges(player, int.MaxValue);
        Action tick = () => charges.Tick(1f / 60f);

        Assert.Equal(0, Allocations.Measure(tick, Warmup));
        Assert.False(charges.IsUsing);
    }

    [Fact]
    public void Ticking_and_using_skills_allocates_nothing()
    {
        using var fixture = Combat.EncounterFixture.WithPlayerAndEnemy(out var player, out _);
        var slots = new Game.Domain.Combat.SkillSlots(player, fixture.Encounter, 2);
        slots.Equip(0, Combat.Skills.SkillTestData.Create(
            "skill.test_restore",
            1e-3f,
            Game.Domain.Content.SkillTargeting.Self,
            [new RestoreStaminaEffect(1)],
            null));
        var used = 0;
        Action step = () =>
        {
            slots.Tick(1f / 60f);
            used += slots.TryUse(0, System.Numerics.Vector2.Zero, System.Numerics.Vector2.UnitX) ? 1 : 0;
        };

        Assert.Equal(0, Allocations.Measure(step, Warmup));
        Assert.True(used > 0);
    }

    [Fact]
    public void Shining_the_lure_and_pulling_allocates_nothing()
    {
        var lure = new Game.Domain.Combat.Lure(Combat.CombatTestData.Player(), "cat");
        var enemy = Combat.Enemies.EnemyTestData.PouncerDefinition;
        var held = false;
        var pulled = 0;
        Action step = () =>
        {
            held = !held;
            lure.Step(1f / 600f, held, System.Numerics.Vector2.Zero, System.Numerics.Vector2.UnitX);
            pulled += lure.TryPull(enemy, System.Numerics.Vector2.Zero, out _) ? 1 : 0;
        };

        Assert.Equal(0, Allocations.Measure(step, Warmup));
        Assert.True(pulled > 0);
    }

    [Fact]
    public void Flying_a_projectile_allocates_nothing()
    {
        var flight = new Game.Domain.Combat.Projectiles.ProjectileFlight(
            Combat.Projectiles.ProjectileTests.Bolt(speed: 1f, lifetime: 1e6f, maxHits: int.MaxValue),
            System.Numerics.Vector2.Zero,
            System.Numerics.Vector2.UnitX);
        Action step = () => flight.Step(1f / 60f);

        Assert.Equal(0, Allocations.Measure(step, Warmup));
        Assert.False(flight.IsDone);
    }
}
