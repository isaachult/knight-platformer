namespace Game.Domain.Combat.Contracts;

/// <summary>Which side a combatant fights on. Hits between combatants of one team are ignored unless friendly fire is on.</summary>
public enum Team
{
    /// <summary>Not a team; <c>default</c>. Combatants must have a real team.</summary>
    None = 0,

    /// <summary>The player (and later its allies). A player-team combatant dying raises <see cref="PlayerDied"/>.</summary>
    Player = 1,

    /// <summary>Enemies. An enemy-team combatant dying raises <see cref="EnemyKilled"/>.</summary>
    Enemy = 2,
}
