using System.Numerics;
using Game.Domain.Combat.Contracts;
using Game.Domain.Combat.Effects;
using Game.Domain.Shared.Stats;
using static Game.Domain.Tests.Combat.CombatTestData;
using static Game.Domain.Tests.Combat.Effects.EffectTestData;

namespace Game.Domain.Tests.Combat.Effects;

public class EncounterEffectTests
{
    [Fact]
    public void Damage_effects_hit_the_target_through_the_normal_hit_rules()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out var enemy);

        var result = fixture.Encounter.ApplyEffects(List(new DealDamageEffect(30, 4)), PlayerOnEnemy);

        Assert.Equal(new HitResult(HitOutcome.Landed, 30, false, 4), result.Hit);
        Assert.Equal(70, enemy.Health);
    }

    [Fact]
    public void Several_damage_effects_add_up_and_invulnerability_after_the_first_stops_the_rest()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out var enemy);

        // The first hit grants hit invulnerability, so the second is ignored; the result is still "landed".
        var result = fixture.Encounter.ApplyEffects(List(new DealDamageEffect(10, 1), new DealDamageEffect(5, 2)), PlayerOnEnemy);

        Assert.Equal(new HitResult(HitOutcome.Landed, 10, false, 1), result.Hit);
        Assert.Equal(90, enemy.Health);
    }

    [Fact]
    public void A_damage_effect_on_the_own_team_is_ignored_and_says_why()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out var player, out _);

        var result = fixture.Encounter.ApplyEffects(List(new DealDamageEffect(10)), PlayerOnEnemy with { Target = PlayerId });

        Assert.Equal(HitOutcome.SameTeam, result.Hit.Outcome);
        Assert.Equal(100, player.Health);
    }

    [Fact]
    public void Without_damage_effects_the_hit_outcome_is_none()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out _);

        var result = fixture.Encounter.ApplyEffects(List(new HealEffect(5)), PlayerOnEnemy);

        Assert.Equal(HitOutcome.None, result.Hit.Outcome);
    }

    [Fact]
    public void A_heal_restores_health_up_to_the_maximum_and_records_it()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out var player, out _);
        _ = fixture.Encounter.ResolveHit(EnemyId, PlayerId, new Hit(Team.Enemy, 30));
        var heals = new List<Healed>();
        using var subscription = fixture.Bus.Subscribe<Healed>(heals.Add);

        var result = fixture.Encounter.ApplyEffects(List(new HealEffect(50)), PlayerOnEnemy);
        _ = fixture.Encounter.Tick(0);

        Assert.Equal(30, result.Healed);
        Assert.Equal(100, player.Health);
        Assert.Equal([new Healed(PlayerId, 30, 100)], heals);
    }

    [Fact]
    public void A_heal_at_full_health_or_on_the_dead_does_nothing()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out var enemy);
        _ = fixture.Encounter.ResolveHit(PlayerId, EnemyId, new Hit(Team.Player, 500));

        var full = fixture.Encounter.ApplyEffects(List(new HealEffect(10)), PlayerOnEnemy);
        var dead = fixture.Encounter.ApplyEffects(List(new HealEffect(10, EffectSubject.Target)), PlayerOnEnemy);

        Assert.Equal(0, full.Healed);
        Assert.Equal(0, dead.Healed);
        Assert.Equal(0, enemy.Health);
    }

    [Fact]
    public void Stamina_is_restored_up_to_the_maximum()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out var player, out _);
        Assert.True(fixture.Encounter.TrySpendStamina(PlayerId, 60));

        _ = fixture.Encounter.ApplyEffects(List(new RestoreStaminaEffect(25)), PlayerOnEnemy);
        Assert.Equal(65, player.Stamina, 3);

        _ = fixture.Encounter.ApplyEffects(List(new RestoreStaminaEffect(500)), PlayerOnEnemy);
        Assert.Equal(MaxStamina, player.Stamina, 3);
    }

    [Fact]
    public void Timed_modifiers_go_through_the_stat_pipeline_and_expire()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out var enemy);
        var slow = new AddModifiersEffect([new Modifier(CoreStats.KnockbackResistance, ModifierOp.Flat, 0.5f)], 1f);

        _ = fixture.Encounter.ApplyEffects(List(slow), PlayerOnEnemy);
        Assert.Equal(0.5f, enemy.Stats.Value(CoreStats.KnockbackResistance), 3);
        Assert.Single(enemy.Stats.GrantsOf(Skill));

        _ = fixture.Encounter.Tick(1.01f);
        Assert.Equal(0f, enemy.Stats.Value(CoreStats.KnockbackResistance), 3);
    }

    [Fact]
    public void Each_use_is_its_own_grant()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out var player, out _);
        var haste = new AddModifiersEffect([new Modifier(CoreStats.MaxStamina, ModifierOp.Flat, 10)], 5f, EffectSubject.Self);

        _ = fixture.Encounter.ApplyEffects(List(haste), PlayerOnEnemy);
        _ = fixture.Encounter.ApplyEffects(List(haste), PlayerOnEnemy);

        Assert.Equal(2, player.Stats.GrantsOf(Skill).Count);
        Assert.Equal(MaxStamina + 20, player.MaxStamina, 3);
    }

    [Fact]
    public void Timed_modifiers_need_the_source_content()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out _);
        var slow = new AddModifiersEffect([new Modifier(CoreStats.MaxStamina, ModifierOp.Flat, 1)], 1f);

        _ = Assert.Throws<ArgumentException>(() => fixture.Encounter.ApplyEffects(List(slow), PlayerOnEnemy with { SourceContent = default }));
    }

    [Fact]
    public void Effects_on_someone_not_in_the_encounter_are_skipped()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out _);
        var absent = PlayerOnEnemy with { Target = SecondEnemyId };

        var result = fixture.Encounter.ApplyEffects(
            List(new DealDamageEffect(5), new HealEffect(5, EffectSubject.Target), new AddModifiersEffect([new Modifier(CoreStats.MaxStamina, ModifierOp.Flat, 1)], 1f)),
            absent);

        Assert.Equal(HitOutcome.NotInEncounter, result.Hit.Outcome);
        Assert.Equal(0, result.Healed);
    }

    [Fact]
    public void A_spawn_records_a_request_published_at_the_next_tick_before_combatant_events()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out _);
        var spawns = new List<SpawnRequested>();
        var order = new List<string>();
        using var a = fixture.Bus.Subscribe<SpawnRequested>(spawn => { spawns.Add(spawn); order.Add("spawn"); });
        using var b = fixture.Bus.Subscribe<DamageDealt>(_ => order.Add("damage"));

        var result = fixture.Encounter.ApplyEffects(List(new DealDamageEffect(5), new SpawnEffect(Bolt)), PlayerOnEnemy);
        Assert.Empty(spawns);
        _ = fixture.Encounter.Tick(0);

        Assert.Equal(1, result.Spawned);
        Assert.Equal([new SpawnRequested(PlayerId, Team.Player, Bolt, new Vector2(1, 2), Vector2.UnitX)], spawns);
        Assert.Equal(["spawn", "damage"], order);
    }

    [Fact]
    public void Spawns_still_happen_when_the_source_has_left()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out _);
        Assert.True(fixture.Encounter.Remove(PlayerId));

        var result = fixture.Encounter.ApplyEffects(List(new SpawnEffect(Bolt), new DealDamageEffect(5)), PlayerOnEnemy);

        Assert.Equal(1, result.Spawned);
        Assert.True(result.Hit.Landed);
    }

    [Fact]
    public void CheckHit_says_whether_a_hit_would_land_and_changes_nothing()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out var enemy);

        Assert.Equal(HitOutcome.Landed, fixture.Encounter.CheckHit(PlayerId, Team.Player, EnemyId));
        Assert.Equal(HitOutcome.SameTeam, fixture.Encounter.CheckHit(PlayerId, Team.Enemy, EnemyId));
        Assert.Equal(HitOutcome.SameTeam, fixture.Encounter.CheckHit(EnemyId, Team.Player, EnemyId));
        Assert.Equal(HitOutcome.NotInEncounter, fixture.Encounter.CheckHit(PlayerId, Team.Player, SecondEnemyId));
        Assert.Equal(100, enemy.Health);

        _ = fixture.Encounter.ResolveHit(PlayerId, EnemyId, new Hit(Team.Player, 10));
        Assert.Equal(HitOutcome.Invulnerable, fixture.Encounter.CheckHit(PlayerId, Team.Player, EnemyId));

        _ = fixture.Encounter.ResolveHit(PlayerId, EnemyId, new Hit(Team.Player, 500));
        fixture.Encounter.Tick(5f);
        _ = fixture.Encounter.ResolveHit(PlayerId, EnemyId, new Hit(Team.Player, 500));
        Assert.Equal(HitOutcome.TargetDead, fixture.Encounter.CheckHit(PlayerId, Team.Player, EnemyId));
    }

    [Fact]
    public void CheckHit_sees_a_dodge_as_invulnerable()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out _);

        Assert.True(fixture.Encounter.TryStartDodge(PlayerId));

        Assert.Equal(HitOutcome.Invulnerable, fixture.Encounter.CheckHit(EnemyId, Team.Enemy, PlayerId));
    }

    [Fact]
    public void CheckHit_refuses_an_unknown_team()
    {
        using var fixture = EncounterFixture.WithPlayerAndEnemy(out _, out _);

        Assert.Throws<ArgumentOutOfRangeException>(() => fixture.Encounter.CheckHit(PlayerId, (Team)42, EnemyId));
    }
}
