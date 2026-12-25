using Game.Domain.Combat.Contracts;
using Game.Domain.Content;
using Game.Domain.Shared.Config;
using Game.Domain.Shared.Stats;

namespace Game.Domain.Combat;

/// <summary>
/// Builds combatants from content. Every combatant knows every stat in the registry (so any modifier can
/// apply to it), with its own base values on top of the stats' defaults.
/// </summary>
public static class CombatantFactory
{
    /// <summary>Builds the player's combatant at full health and stamina, on <see cref="Team.Player"/>.</summary>
    /// <param name="id">The combatant's ID; the player keeps it across rooms.</param>
    /// <param name="player">The player content (its base stats).</param>
    /// <param name="content">All loaded content; its stats are the combatant's stats.</param>
    /// <param name="config">Global rules (the allowed percent modifier range).</param>
    /// <exception cref="ArgumentException">The registry lacks a stat a combatant needs (validated content always has them).</exception>
    public static Combatant CreatePlayer(CombatantId id, PlayerDefinition player, ContentRegistry content, GameConfig config)
    {
        ArgumentNullException.ThrowIfNull(player);
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(config);
        var range = config.ModifierPercentRange;
        return new Combatant(
            id,
            Team.Player,
            content.All<StatDefinition>(),
            player.BaseStatValues,
            new Shared.Stats.PercentRange(range.Min, range.Max));
    }

    /// <summary>Builds an enemy's combatant at full health and stamina, on <see cref="Team.Enemy"/>.</summary>
    /// <param name="id">The combatant's ID, unique in the encounter.</param>
    /// <param name="enemy">The enemy content (its base stats).</param>
    /// <param name="content">All loaded content; its stats are the combatant's stats.</param>
    /// <param name="config">Global rules (the allowed percent modifier range).</param>
    /// <exception cref="ArgumentException">The registry lacks a stat a combatant needs (validated content always has them).</exception>
    public static Combatant CreateEnemy(CombatantId id, EnemyDefinition enemy, ContentRegistry content, GameConfig config)
    {
        ArgumentNullException.ThrowIfNull(enemy);
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(config);
        var range = config.ModifierPercentRange;
        return new Combatant(
            id,
            Team.Enemy,
            content.All<StatDefinition>(),
            enemy.BaseStatValues,
            new Shared.Stats.PercentRange(range.Min, range.Max));
    }
}
