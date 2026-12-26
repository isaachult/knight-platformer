using System.Numerics;
using Game.Domain.Combat;
using Game.Domain.Combat.Contracts;
using Game.Domain.Shared;
using Game.Domain.Shared.Stats;
using static Game.Domain.Tests.Combat.CombatTestData;

namespace Game.Domain.Tests.Combat.Skills;

public sealed class SkillSlotsTests : IDisposable
{
    private static readonly Vector2 Position = new(1f, 2f);
    private readonly EncounterFixture _fixture;
    private readonly Combatant _player;
    private readonly SkillSlots _slots;
    private readonly List<SpawnRequested> _spawns = [];
    private readonly IDisposable _subscription;

    public SkillSlotsTests()
    {
        _fixture = EncounterFixture.WithPlayerAndEnemy(out _player, out _);
        _slots = new SkillSlots(_player, _fixture.Encounter, 2);
        _slots.Equip(0, SkillTestData.Shot());
        _slots.Equip(1, SkillTestData.Guard());
        _subscription = _fixture.Bus.Subscribe<SpawnRequested>(_spawns.Add);
    }

    public void Dispose()
    {
        _subscription.Dispose();
        _fixture.Dispose();
    }

    [Fact]
    public void Equipped_skills_start_ready()
    {
        Assert.True(_slots.IsReady(0));
        Assert.Equal(0f, _slots.Remaining(0));
        Assert.Equal(1f, _slots.Readiness(0));
        Assert.Equal(2, _slots.Count);
    }

    [Fact]
    public void An_aimed_skill_spawns_from_the_user_along_the_aim_then_cools_down()
    {
        Assert.True(_slots.TryUse(0, Position, Vector2.UnitX));
        _ = _fixture.Encounter.Tick(0);

        Assert.Equal([new SpawnRequested(PlayerId, Team.Player, SkillTestData.Bolt, Position, Vector2.UnitX)], _spawns);
        Assert.False(_slots.IsReady(0));
        Assert.Equal(SkillTestData.BoltCooldown, _slots.Remaining(0));
        Assert.Equal(0f, _slots.Readiness(0));
    }

    [Fact]
    public void A_skill_on_cooldown_does_nothing_until_its_cooldown_has_passed()
    {
        _slots.TryUse(0, Position, Vector2.UnitX);

        _slots.Tick(SkillTestData.BoltCooldown / 2);
        Assert.False(_slots.TryUse(0, Position, Vector2.UnitX));
        Assert.Equal(0.5f, _slots.Readiness(0), 4);

        _slots.Tick(SkillTestData.BoltCooldown / 2);
        Assert.True(_slots.TryUse(0, Position, Vector2.UnitX));
        _ = _fixture.Encounter.Tick(0);
        Assert.Equal(2, _spawns.Count);
    }

    [Fact]
    public void Each_slot_has_its_own_cooldown()
    {
        _slots.TryUse(0, Position, Vector2.UnitX);

        Assert.True(_slots.IsReady(1));
        Assert.True(_slots.TryUse(1, Position, Vector2.UnitX));
        Assert.Equal(SkillTestData.GuardCooldown, _slots.Remaining(1));
    }

    [Fact]
    public void A_self_skill_lands_its_effects_on_the_user()
    {
        _ = _fixture.Encounter.TrySpendStamina(PlayerId, 50);

        _slots.TryUse(1, Position, Vector2.UnitX);

        Assert.Equal(1f, _player.Stats.Value(CoreStats.KnockbackResistance));
        Assert.Equal(MaxStamina - 50 + 20, _player.Stamina);
    }

    [Fact]
    public void The_cooldown_factor_stat_scales_cooldowns_when_used()
    {
        _player.Stats.AddGrant(SourceKind.Timed, ContentKey.Parse("skill.test"), [new Modifier(CoreStats.SkillCooldownFactor, ModifierOp.Flat, -0.5f)], null, 100);

        _slots.TryUse(0, Position, Vector2.UnitX);

        Assert.Equal(SkillTestData.BoltCooldown * 0.5f, _slots.Remaining(0), 4);
    }

    [Fact]
    public void Empty_slots_and_a_dead_user_use_nothing()
    {
        _slots.Equip(0, null);
        Assert.False(_slots.TryUse(0, Position, Vector2.UnitX));
        Assert.Null(_slots[0]);

        _ = _fixture.Encounter.ResolveHit(EnemyId, PlayerId, new Hit(Team.Enemy, 10_000));
        Assert.False(_slots.TryUse(1, Position, Vector2.UnitX));
    }

    [Fact]
    public void Equipping_again_makes_the_slot_ready()
    {
        _slots.TryUse(0, Position, Vector2.UnitX);

        _slots.Equip(0, SkillTestData.Guard());

        Assert.True(_slots.IsReady(0));
        Assert.Equal(1f, _slots.Readiness(0));
    }

    [Fact]
    public void Bad_arguments_throw()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SkillSlots(_player, _fixture.Encounter, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => _slots.TryUse(2, Position, Vector2.UnitX));
        Assert.Throws<ArgumentOutOfRangeException>(() => _slots.Remaining(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => _slots.Tick(-1f));
        var bare = new Combatant(PlayerId, Team.Player, Definitions().Where(d => d.Id != CoreStats.SkillCooldownFactor));
        Assert.Throws<ArgumentException>(() => new SkillSlots(bare, _fixture.Encounter, 2));
    }
}
