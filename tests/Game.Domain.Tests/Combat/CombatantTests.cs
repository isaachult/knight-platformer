using Game.Domain.Combat;
using Game.Domain.Combat.Contracts;
using Game.Domain.Shared;
using Game.Domain.Shared.Stats;
using static Game.Domain.Tests.Combat.CombatTestData;

namespace Game.Domain.Tests.Combat;

public class CombatantTests
{
    private static readonly ContentKey Curse = ContentKey.Parse("status.curse");

    [Fact]
    public void Starts_at_full_health_and_stamina()
    {
        var combatant = Player();

        Assert.Equal(100, combatant.Health);
        Assert.Equal(100, combatant.MaxHealth);
        Assert.Equal(MaxStamina, combatant.Stamina);
        Assert.False(combatant.IsDead);
        Assert.False(combatant.IsInvulnerable);
        Assert.False(combatant.IsDodging);
    }

    [Fact]
    public void Base_values_override_the_defaults()
    {
        var combatant = Enemy(baseValues: new Dictionary<StatId, float> { [CoreStats.MaxHealth] = 30.5f });

        Assert.Equal(31, combatant.Health);
    }

    [Fact]
    public void A_missing_combat_stat_is_rejected()
    {
        var definitions = Definitions().Where(d => d.Id != CoreStats.DodgeCost);

        var exception = Assert.Throws<ArgumentException>(() => new Combatant(PlayerId, Team.Player, definitions));

        Assert.Contains("stat.dodge_cost", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Needs_a_valid_id_and_a_real_team()
    {
        _ = Assert.Throws<ArgumentException>(() => new Combatant(default, Team.Player, Definitions()));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => new Combatant(PlayerId, Team.None, Definitions()));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => new Combatant(PlayerId, (Team)99, Definitions()));
    }

    [Fact]
    public void Max_health_must_not_go_below_1()
    {
        var definitions = Definitions().Select(d => d.Id == CoreStats.MaxHealth ? new StatDefinition(CoreStats.MaxHealth, 100, 0, 9_999) : d);

        var exception = Assert.Throws<ArgumentException>(() => new Combatant(PlayerId, Team.Player, definitions));

        Assert.Contains("stat.max_health", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_timed_max_stamina_buff_expiring_during_a_tick_clamps_stamina()
    {
        using var fixture = new EncounterFixture();
        var player = Player();
        fixture.Encounter.Add(player);
        _ = player.Stats.AddGrant(SourceKind.Timed, Curse, [new Modifier(CoreStats.MaxStamina, ModifierOp.Flat, 50)], duration: 2);

        // No regen delay at the start: one second of regen at 50/s fills the larger pool.
        fixture.Encounter.Tick(1f);
        Assert.Equal(150, player.Stamina, 3);

        fixture.Encounter.Tick(1.5f);
        Assert.Equal(MaxStamina, player.MaxStamina);
        Assert.Equal(MaxStamina, player.Stamina);
    }

    [Fact]
    public void A_max_health_drop_clamps_health_and_a_rise_keeps_it()
    {
        var combatant = Player();

        var curse = combatant.Stats.AddGrant(SourceKind.Status, Curse, [new Modifier(CoreStats.MaxHealth, ModifierOp.Flat, -40)]);
        Assert.Equal(60, combatant.Health);

        _ = combatant.Stats.RemoveBySource(curse);
        Assert.Equal(100, combatant.MaxHealth);
        Assert.Equal(60, combatant.Health);
    }

    [Fact]
    public void A_max_stamina_drop_clamps_stamina_and_a_rise_keeps_it()
    {
        var combatant = Player();

        var curse = combatant.Stats.AddGrant(SourceKind.Status, Curse, [new Modifier(CoreStats.MaxStamina, ModifierOp.Flat, -60)]);
        Assert.Equal(40, combatant.Stamina);

        _ = combatant.Stats.RemoveBySource(curse);
        Assert.Equal(40, combatant.Stamina);
    }
}
