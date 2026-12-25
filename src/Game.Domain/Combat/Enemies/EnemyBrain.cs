using System.Numerics;
using Game.Domain.Content;

namespace Game.Domain.Combat.Enemies;

/// <summary>What an enemy is doing.</summary>
public enum EnemyState
{
    /// <summary>Hasn't noticed a target (or its target is gone): stands still.</summary>
    Idle = 0,

    /// <summary>Moves toward the target until it is in attack range.</summary>
    Approach = 1,

    /// <summary>The telegraph: stands still, facing locked, before the hit comes out.</summary>
    Windup = 2,

    /// <summary>The hitbox is out.</summary>
    Active = 3,

    /// <summary>After the hit: stands still, open to punishment.</summary>
    Recovery = 4,
}

/// <summary>
/// A melee enemy's behaviour as a small state machine: notice the target, approach it, attack with a readable
/// wind-up, recover, repeat. Plain rules, no engine: the body feeds it positions each physics frame and follows
/// <see cref="MoveDirection"/>, <see cref="Facing"/> and <see cref="IsHitboxActive"/>. Allocates nothing.
/// </summary>
/// <remarks>
/// Once noticed, a target is chased until it dies (no losing interest yet). The attack commits: from the start
/// of the wind-up to the end of recovery the enemy stands still and keeps the facing it had at the start, so
/// stepping aside or dodging beats it.
/// </remarks>
public sealed class EnemyBrain
{
    private readonly EnemyDefinition _enemy;
    private readonly Func<float, bool> _trySpendStamina;
    private double _phaseRemaining;

    /// <summary>Creates the behaviour for one enemy.</summary>
    /// <param name="enemy">The enemy kind.</param>
    /// <param name="trySpendStamina">Spends the attack's stamina cost; false if there isn't enough. Created once.</param>
    public EnemyBrain(EnemyDefinition enemy, Func<float, bool> trySpendStamina)
    {
        ArgumentNullException.ThrowIfNull(enemy);
        ArgumentNullException.ThrowIfNull(trySpendStamina);
        _enemy = enemy;
        _trySpendStamina = trySpendStamina;
    }

    /// <summary>The current state.</summary>
    public EnemyState State { get; private set; }

    /// <summary>Where to move this frame: a unit vector, or zero to stand still.</summary>
    public Vector2 MoveDirection { get; private set; }

    /// <summary>Where the enemy faces: a unit vector (+y, toward the camera, until it first sees a target).</summary>
    public Vector2 Facing { get; private set; } = Vector2.UnitY;

    /// <summary>Counts attacks started; a change means a new swing (each swing hits a target at most once).</summary>
    public int SwingNumber { get; private set; }

    /// <summary>True while the attack's hitbox should be out.</summary>
    public bool IsHitboxActive => State == EnemyState.Active;

    /// <summary>True during the wind-up (show the telegraph).</summary>
    public bool IsTelegraphing => State == EnemyState.Windup;

    /// <summary>Advances the behaviour by one frame.</summary>
    /// <param name="deltaSeconds">Frame time; finite and not negative.</param>
    /// <param name="position">The enemy's position on the ground plane.</param>
    /// <param name="target">The target's position, or null when there is no live target.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="deltaSeconds"/> is negative or not finite.</exception>
    public void Step(float deltaSeconds, Vector2 position, Vector2? target)
    {
        if (!(float.IsFinite(deltaSeconds) && deltaSeconds >= 0f))
        {
            throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "Must be finite and not negative.");
        }

        MoveDirection = Vector2.Zero;
        switch (State)
        {
            case EnemyState.Idle:
                if (target is { } seen && Vector2.Distance(position, seen) <= _enemy.NoticeRange)
                {
                    State = EnemyState.Approach;
                    Approach(position, seen);
                }

                break;
            case EnemyState.Approach:
                if (target is { } chased)
                {
                    Approach(position, chased);
                }
                else
                {
                    State = EnemyState.Idle;
                }

                break;
            default:
                AdvanceAttack(deltaSeconds, target is not null);
                break;
        }
    }

    private void Approach(Vector2 position, Vector2 target)
    {
        var offset = target - position;
        var distance = offset.Length();
        if (distance > 1e-4f)
        {
            Facing = offset / distance;
        }

        if (distance <= _enemy.AttackRange && _trySpendStamina(_enemy.Attack.StaminaCost))
        {
            State = EnemyState.Windup;
            _phaseRemaining = _enemy.Attack.WindupSeconds;
            SwingNumber++;
            return;
        }

        // In range without the stamina: wait where it is.
        MoveDirection = distance <= _enemy.AttackRange ? Vector2.Zero : Facing;
    }

    private void AdvanceAttack(double seconds, bool hasTarget)
    {
        var attack = _enemy.Attack;

        // Several phases can end in one long frame; carry the leftover time into the next phase.
        while (State is EnemyState.Windup or EnemyState.Active or EnemyState.Recovery && seconds >= _phaseRemaining)
        {
            seconds -= _phaseRemaining;
            switch (State)
            {
                case EnemyState.Windup:
                    // Stop here, so the active phase is seen for at least one tick; the leftover still counts.
                    State = EnemyState.Active;
                    _phaseRemaining = attack.ActiveSeconds - seconds;
                    return;
                case EnemyState.Active:
                    State = EnemyState.Recovery;
                    _phaseRemaining = attack.RecoverySeconds;
                    break;
                default:
                    // Back to chasing next frame; idle if the target is gone.
                    State = hasTarget ? EnemyState.Approach : EnemyState.Idle;
                    return;
            }
        }

        _phaseRemaining -= seconds;
    }
}
