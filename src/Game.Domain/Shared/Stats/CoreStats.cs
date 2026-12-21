namespace Game.Domain.Shared.Stats;

/// <summary>
/// Stats the code reads directly. All other stats exist only as content. Every stat listed here must
/// have a file in <c>game/content/stats/</c>; loading fails without it. (Named <c>CoreStats</c>,
/// not <c>Stats</c>, so it doesn't clash with the <c>Game.Domain.Shared.Stats</c> namespace.)
/// </summary>
public static class CoreStats
{
    /// <summary>Maximum health. Combatants clamp current HP when it drops and keep it when it rises (decision 0005).</summary>
    public static readonly StatId MaxHealth = StatId.Parse("stat.max_health");

    /// <summary>
    /// Every stat the code reads. Add new ones here too. Keep this last: static fields initialise in
    /// order, so the fields above must come first or <c>All</c> would hold default IDs.
    /// </summary>
    public static IReadOnlyList<StatId> All { get; } = [MaxHealth];
}
