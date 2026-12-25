using Game.Domain.Content;
using static Game.Domain.Tests.Combat.Weapons.WeaponTestData;

namespace Game.Domain.Tests.Combat.Enemies;

internal static class EnemyTestData
{
    public const float NoticeRange = 8f;
    public const float AttackRange = 2f;

    // Step(): wind-up 0.125, active 0.125, recovery 0.25; reach 2.5 (more than the attack range).
    public static EnemyDefinition Enemy(float stamina = 0) =>
        EnemyDefinition.TryCreate("enemy.sample", [("stat.max_health", 60f)], 2f, Step(stamina: stamina) with { Reach = 2.5f }, NoticeRange, AttackRange, out var enemy, out var problems)
            ? enemy
            : throw new InvalidOperationException(string.Join(" ", problems));
}
