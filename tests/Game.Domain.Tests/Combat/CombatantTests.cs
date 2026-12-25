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
