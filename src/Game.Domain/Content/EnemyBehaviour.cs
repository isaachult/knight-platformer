using System.Globalization;
using Game.Domain.Shared;

namespace Game.Domain.Content;

/// <summary>How an enemy fights.</summary>
public enum EnemyBehaviourKind
{
    /// <summary>Walks up to the target and attacks in reach.</summary>
    Melee = 0,

    /// <summary>Keeps its distance: closes in to attack range, backs off when the target comes closer than <see cref="EnemyBehaviour.KeepDistance"/>, and shoots.</summary>
    Ranged = 1,

    /// <summary>Like melee, but the attack's active phase is a leap of <see cref="EnemyBehaviour.LeapDistance"/> along its facing.</summary>
    Pounce = 2,
}

/// <summary>An enemy's behaviour kind and the numbers that kind needs (the others stay 0).</summary>
/// <param name="Kind">How it fights.</param>
/// <param name="KeepDistance">Ranged: closer than this, it backs away. Positive and less than the attack range.</param>
/// <param name="LeapDistance">Pounce: how far the leap goes during the attack's active phase. Positive.</param>
/// <param name="Projectile">Ranged: the projectile it shoots when its attack goes active (a <c>projectile.*</c> ID).</param>
public sealed record EnemyBehaviour(EnemyBehaviourKind Kind, float KeepDistance = 0f, float LeapDistance = 0f, ContentKey Projectile = default)
{
    /// <summary>A plain melee enemy.</summary>
    public static EnemyBehaviour Melee { get; } = new(EnemyBehaviourKind.Melee);

    internal void Validate(float attackRange, AttackDefinition? attack, List<string> problems)
    {
        // A number another kind uses is most likely a copy-paste slip.
        if (Kind != EnemyBehaviourKind.Ranged && KeepDistance != 0f)
        {
            problems.Add(Invariant($"Only a ranged enemy has a keep distance, but it is {KeepDistance}; set it to 0."));
        }

        if (Kind != EnemyBehaviourKind.Pounce && LeapDistance != 0f)
        {
            problems.Add(Invariant($"Only a pouncing enemy has a leap distance, but it is {LeapDistance}; set it to 0."));
        }

        if (Kind == EnemyBehaviourKind.Ranged && !ContentId<ProjectileDefinition>.TryFrom(Projectile, out _))
        {
            problems.Add("A ranged enemy needs a projectile ID (projectile.<name>).");
        }
        else if (Kind != EnemyBehaviourKind.Ranged && Projectile != default)
        {
            problems.Add("Only a ranged enemy has a projectile; leave it empty.");
        }

        switch (Kind)
        {
            case EnemyBehaviourKind.Melee:
                RequireReachCoversRange(attackRange, attack, 0f, problems);
                break;
            case EnemyBehaviourKind.Ranged:
                if (!(float.IsFinite(KeepDistance) && KeepDistance > 0f && KeepDistance < attackRange))
                {
                    problems.Add(Invariant($"A ranged enemy's keep distance ({KeepDistance}) must be greater than 0 and less than its attack range ({attackRange})."));
                }

                break;
            case EnemyBehaviourKind.Pounce:
                if (!(float.IsFinite(LeapDistance) && LeapDistance > 0f))
                {
                    problems.Add(Invariant($"A pouncing enemy's leap distance ({LeapDistance}) must be greater than 0."));
                }
                else
                {
                    RequireReachCoversRange(attackRange, attack, LeapDistance, problems);
                }

                break;
            default:
                problems.Add(Invariant($"Unknown enemy behaviour ({(int)Kind})."));
                break;
        }
    }

    private static void RequireReachCoversRange(float attackRange, AttackDefinition? attack, float leap, List<string> problems)
    {
        if (attack is not null && float.IsFinite(attackRange) && float.IsFinite(attack.Reach) && attackRange > attack.Reach + leap)
        {
            problems.Add(leap > 0f
                ? Invariant($"The attack range ({attackRange}) must not exceed the attack's reach plus the leap ({attack.Reach + leap}), or the attack starts out of reach.")
                : Invariant($"The attack range ({attackRange}) must not exceed the attack's reach ({attack.Reach}), or the attack starts out of reach."));
        }
    }

    private static string Invariant(FormattableString message) => message.ToString(CultureInfo.InvariantCulture);
}
