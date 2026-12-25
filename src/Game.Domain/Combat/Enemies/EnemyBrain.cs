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

    /// <summary>Follows a lure point and ignores targets.</summary>
    Lured = 5,

    /// <summary>The lure just went out: stands confused for a moment, then goes back to idle.</summary>
    Distracted = 6,
}

/// <summary>
/// An enemy's behaviour as a small state machine: notice the target, approach it, attack with a readable
/// wind-up, recover, repeat. Plain rules, no engine: the body feeds it positions each physics frame and follows
/// <see cref="MoveDirection"/>, <see cref="Facing"/>, <see cref="LeapSpeed"/> and <see cref="IsHitboxActive"/>.
/// Allocates nothing.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>Once noticed, a target is chased until it dies (no losing interest yet).</item>
/// <item>The attack commits: from the start of the wind-up to the end of recovery the enemy keeps the facing it
/// had at the start and doesn't walk, so stepping aside or dodging beats it. A pouncing enemy leaps along that
/// facing during the active phase.</item>
/// <item>A ranged enemy closes in to attack range and backs away from a target nearer than its keep distance.</item>
/// <item>A lure pull (<see cref="LurePull"/>) takes over after any committed attack: the enemy walks to the point
/// and ignores targets; when the pull stops it is distracted for the pull's last distract time, then idle.</item>
/// </list>
/// </remarks>
public sealed class EnemyBrain
{
    private readonly EnemyDefinition _enemy;
    private readonly Func<float, bool> _trySpendStamina;
    // Closer than this to the lure point counts as there (a precision limit, not tuning).
    private const float LureArrivedDistance = 0.1f;

    private double _phaseRemaining;
    private float _distractSeconds;
    private bool _blocked;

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

    /// <summary>
    /// Ranged only: counts shots, one each time an attack goes active; a change means "shoot now", along
    /// <see cref="Facing"/> (locked since the wind-up started, so the telegraph shows where it goes).
    /// </summary>
    public int ShotNumber { get; private set; }

    /// <summary>True while the attack's hitbox should be out.</summary>
    public bool IsHitboxActive => State == EnemyState.Active;

    /// <summary>True during the wind-up (show the telegraph).</summary>
    public bool IsTelegraphing => State == EnemyState.Windup;

    /// <summary>
    /// A pounce's speed along <see cref="Facing"/> during the active phase (leap distance over active time); 0 when
    /// not leaping. The body moves at exactly this speed, ignoring its acceleration.
    /// </summary>
    public float LeapSpeed =>
        State == EnemyState.Active && _enemy.Behaviour.Kind == EnemyBehaviourKind.Pounce
            ? _enemy.Behaviour.LeapDistance / _enemy.Attack.ActiveSeconds
            : 0f;

    /// <summary>Advances the behaviour by one frame.</summary>
    /// <param name="deltaSeconds">Frame time; finite and not negative.</param>
    /// <param name="position">The enemy's position on the ground plane.</param>
    /// <param name="target">The target's position, or null when there is no live target.</param>
    /// <param name="lure">A lure pulling this enemy this frame, or null.</param>
    /// <param name="blocked">
    /// The body moved much less than it tried to last frame (a wall or another body in the way). A ranged enemy that
    /// can't back away any further then fights back from inside its keep distance instead of pressing into it.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="deltaSeconds"/> is negative or not finite, or the lure's point or distract time isn't finite.
    /// </exception>
    public void Step(float deltaSeconds, Vector2 position, Vector2? target, LurePull? lure = null, bool blocked = false)
    {
        if (!(float.IsFinite(deltaSeconds) && deltaSeconds >= 0f))
        {
            throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "Must be finite and not negative.");
        }

        if (lure is { } checkedPull && !(float.IsFinite(checkedPull.Point.X) && float.IsFinite(checkedPull.Point.Y) && float.IsFinite(checkedPull.DistractSeconds)))
        {
            throw new ArgumentOutOfRangeException(nameof(lure), "The lure's point and distract time must be finite.");
        }

        _blocked = blocked;

        MoveDirection = Vector2.Zero;
        if (lure is { } pull && State is EnemyState.Idle or EnemyState.Approach or EnemyState.Lured or EnemyState.Distracted)
        {
            State = EnemyState.Lured;
            _distractSeconds = Math.Max(0f, pull.DistractSeconds);
            Follow(position, pull.Point);
            return;
        }

        switch (State)
        {
            case EnemyState.Lured:
                State = EnemyState.Distracted;
                _phaseRemaining = _distractSeconds;
                AdvanceDistraction(deltaSeconds);
                break;
            case EnemyState.Distracted:
                AdvanceDistraction(deltaSeconds);
                break;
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

        // A ranged enemy backs off from a target that comes too close, facing it, before it attacks again;
        // against a wall it fights back where it stands.
        if (_enemy.Behaviour.Kind == EnemyBehaviourKind.Ranged && distance < _enemy.Behaviour.KeepDistance && !_blocked)
        {
            MoveDirection = -Facing;
            return;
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

    private void Follow(Vector2 position, Vector2 point)
    {
        var offset = point - position;
        var distance = offset.Length();
        if (distance > LureArrivedDistance)
        {
            Facing = offset / distance;
            MoveDirection = Facing;
        }
    }

    private void AdvanceDistraction(double seconds)
    {
        _phaseRemaining -= seconds;
        if (_phaseRemaining <= 0)
        {
            State = EnemyState.Idle;
        }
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
                    if (_enemy.Behaviour.Kind == EnemyBehaviourKind.Ranged)
                    {
                        ShotNumber++;
                    }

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
