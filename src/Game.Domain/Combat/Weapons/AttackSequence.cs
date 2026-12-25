using Game.Domain.Content;

namespace Game.Domain.Combat.Weapons;

/// <summary>Which attack button was pressed.</summary>
public enum AttackKind
{
    /// <summary>No press.</summary>
    None = 0,

    /// <summary>The light attack: the next combo step.</summary>
    Light = 1,

    /// <summary>The heavy attack.</summary>
    Heavy = 2,
}

/// <summary>Where an attack is in its timing.</summary>
public enum AttackPhase
{
    /// <summary>Not attacking.</summary>
    Idle = 0,

    /// <summary>Before the hitbox comes out (the readable part).</summary>
    Windup = 1,

    /// <summary>The hitbox is out.</summary>
    Active = 2,

    /// <summary>After the hitbox, before the attacker can act again.</summary>
    Recovery = 3,
}

/// <summary>
/// One attacker's weapon timing: combo steps, the heavy attack, buffering and the combo window. Plain rules,
/// no engine: presentation presses, ticks, and shows the hitbox while <see cref="Phase"/> is
/// <see cref="AttackPhase.Active"/>. Allocates nothing.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>A press while idle starts an attack at once (if the stamina can be spent).</item>
/// <item>A press during an attack is buffered (the last one wins) and starts the next attack when this one's
/// recovery ends: a light press continues the combo, a heavy press does the heavy attack. If the stamina
/// can't be spent then, the press is dropped.</item>
/// <item>After a recovery with nothing buffered, a light press within <see cref="WeaponDefinition.ComboWindowSeconds"/>
/// continues the combo; later it starts over. After the last step, and after a heavy attack, it starts over.</item>
/// <item>Attacks commit: only <see cref="Cancel"/> (a dodge during recovery) ends one early.</item>
/// <item>The active phase lasts at least one tick, however short it is, so presentation always sees it.</item>
/// </list>
/// </remarks>
public sealed class AttackSequence
{
    private readonly WeaponDefinition _weapon;
    private readonly Func<float, bool> _trySpendStamina;
    private double _phaseRemaining;
    private double _comboWindowRemaining;
    private int _nextStep;
    private AttackKind _buffered;

    /// <summary>Creates the timing for <paramref name="weapon"/>.</summary>
    /// <param name="weapon">The weapon.</param>
    /// <param name="trySpendStamina">Spends an attack's stamina cost; false if there isn't enough. Created once.</param>
    public AttackSequence(WeaponDefinition weapon, Func<float, bool> trySpendStamina)
    {
        ArgumentNullException.ThrowIfNull(weapon);
        ArgumentNullException.ThrowIfNull(trySpendStamina);
        _weapon = weapon;
        _trySpendStamina = trySpendStamina;
    }

    /// <summary>The weapon.</summary>
    public WeaponDefinition Weapon => _weapon;

    /// <summary>The current phase.</summary>
    public AttackPhase Phase { get; private set; }

    /// <summary>The attack in progress; null while idle.</summary>
    public AttackDefinition? Current { get; private set; }

    /// <summary>The combo step in progress (0-based), or -1 for the heavy attack or while idle.</summary>
    public int CurrentStep { get; private set; } = -1;

    /// <summary>Counts every attack started; a change means a new swing (the hitbox forgets who it hit).</summary>
    public int SwingNumber { get; private set; }

    /// <summary>True from the press to the end of recovery.</summary>
    public bool IsAttacking => Phase != AttackPhase.Idle;

    /// <summary>True while the hitbox should be out.</summary>
    public bool IsHitboxActive => Phase == AttackPhase.Active;

    /// <summary>True while a dodge may cancel the attack (during recovery).</summary>
    public bool CanCancel => Phase == AttackPhase.Recovery;

    /// <summary>Presses an attack button: starts an attack now when idle, otherwise buffers it.</summary>
    public void Press(AttackKind kind)
    {
        if (kind == AttackKind.None)
        {
            return;
        }

        if (Phase == AttackPhase.Idle)
        {
            TryStart(kind, continueCombo: _comboWindowRemaining > 0);
        }
        else
        {
            _buffered = kind;
        }
    }

    /// <summary>Ends the attack at once (a dodge during recovery), clears the buffer and starts the combo over.</summary>
    public void Cancel()
    {
        Phase = AttackPhase.Idle;
        Current = null;
        CurrentStep = -1;
        _buffered = AttackKind.None;
        _nextStep = 0;
        _comboWindowRemaining = 0;
    }

    /// <summary>Advances the timing.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="deltaSeconds"/> is negative or not finite.</exception>
    public void Tick(float deltaSeconds)
    {
        if (!(float.IsFinite(deltaSeconds) && deltaSeconds >= 0f))
        {
            throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "Must be finite and not negative.");
        }

        double remaining = deltaSeconds;
        if (Phase == AttackPhase.Idle)
        {
            CountDownComboWindow(remaining);
            return;
        }

        // Several phases can end in one long frame; carry the leftover time into the next phase.
        // Entering the active phase stops the loop, so it is seen for at least one tick; leftover time still
        // counts (the phase remaining may go negative and then ends on the next tick).
        while (Phase != AttackPhase.Idle && remaining >= _phaseRemaining)
        {
            remaining -= _phaseRemaining;
            Advance();
            if (Phase == AttackPhase.Active)
            {
                break;
            }
        }

        if (Phase != AttackPhase.Idle)
        {
            _phaseRemaining -= remaining;
        }
        else
        {
            CountDownComboWindow(remaining);
        }
    }

    private void Advance()
    {
        var attack = Current!;
        switch (Phase)
        {
            case AttackPhase.Windup:
                Phase = AttackPhase.Active;
                _phaseRemaining = attack.ActiveSeconds;
                break;
            case AttackPhase.Active:
                Phase = AttackPhase.Recovery;
                _phaseRemaining = attack.RecoverySeconds;
                break;
            default:
                FinishAttack();
                break;
        }
    }

    private void FinishAttack()
    {
        Phase = AttackPhase.Idle;
        Current = null;
        CurrentStep = -1;
        _comboWindowRemaining = _weapon.ComboWindowSeconds;
        var buffered = _buffered;
        _buffered = AttackKind.None;
        if (buffered != AttackKind.None)
        {
            // A buffered light press always continues the combo; the window only matters for later presses.
            TryStart(buffered, continueCombo: true);
        }
    }

    private void TryStart(AttackKind kind, bool continueCombo)
    {
        var heavy = kind == AttackKind.Heavy;
        var step = heavy ? -1 : (continueCombo ? _nextStep : 0);
        var attack = heavy ? _weapon.Heavy : _weapon.ComboSteps[step];
        if (!_trySpendStamina(attack.StaminaCost))
        {
            return;
        }

        Current = attack;
        CurrentStep = step;
        SwingNumber++;
        Phase = AttackPhase.Windup;
        _phaseRemaining = attack.WindupSeconds;
        // After the last step or a heavy attack, the combo starts over.
        _nextStep = heavy ? 0 : (step + 1) % _weapon.ComboSteps.Count;
    }

    private void CountDownComboWindow(double seconds)
    {
        if (_comboWindowRemaining <= 0)
        {
            return;
        }

        _comboWindowRemaining -= seconds;
        if (_comboWindowRemaining <= 0)
        {
            _comboWindowRemaining = 0;
            _nextStep = 0;
        }
    }
}
