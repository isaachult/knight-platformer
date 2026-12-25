using Game.Domain.Content;
using Game.Domain.Shared;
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

    public static readonly ContentKey Shot = ContentKey.Parse("projectile.test_shot");

    public const float KeepDistance = 4f;
    public const float RangedAttackRange = 7f;
    public const float LeapDistance = 3f;

    /// <summary>Keeps 4 m away and shoots from 7 m.</summary>
    public static EnemyDefinition Ranged() =>
        EnemyDefinition.TryCreate("enemy.shooter", [], 1f, Step(), NoticeRange, RangedAttackRange, out var enemy, out var problems, new EnemyBehaviour(EnemyBehaviourKind.Ranged, KeepDistance: KeepDistance, Projectile: Shot))
            ? enemy
            : throw new InvalidOperationException(string.Join(" ", problems));

    /// <summary>One shared pouncer (two tags), for allocation tests.</summary>
    public static readonly EnemyDefinition PouncerDefinition =
        EnemyDefinition.TryCreate("enemy.pouncer", [], 1f, Step() with { Reach = 1.5f }, NoticeRange, 4f, out var enemy, out _, new EnemyBehaviour(EnemyBehaviourKind.Pounce, LeapDistance: LeapDistance), ["cat", "fluffy"])
            ? enemy
            : throw new InvalidOperationException();

    /// <summary>Starts a pounce from 4 m and leaps 3 m during the 0.125 s active phase (24 m/s).</summary>
    public static EnemyDefinition Pouncer() =>
        EnemyDefinition.TryCreate("enemy.pouncer", [], 1f, Step() with { Reach = 1.5f }, NoticeRange, 4f, out var enemy, out var problems, new EnemyBehaviour(EnemyBehaviourKind.Pounce, LeapDistance: LeapDistance), ["cat"])
            ? enemy
            : throw new InvalidOperationException(string.Join(" ", problems));
}
