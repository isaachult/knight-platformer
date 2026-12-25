using System;
using Game.App;
using Game.Domain.Combat;
using Game.Domain.Combat.Contracts;
using Game.Domain.Combat.Weapons;
using Game.Domain.Content;
using Game.Features.Combat;
using Godot;

namespace Game.Features.Player;

/// <summary>
/// The player's weapon: turns the attack actions into an <see cref="AttackSequence"/> and shows its swings
/// through the <see cref="AttackArea"/> it extends. Each swing hits a target once while it stays in the box.
/// <see cref="PlayerBody"/> drives it every physics frame, so the body can slow down, face the swing and cancel
/// with a dodge.
/// </summary>
public partial class PlayerWeapon : AttackArea
{
    private AttackSequence? _sequence;
    private int _configuredSwing;

    /// <summary>The attack timing; null without a weapon.</summary>
    public AttackSequence? Sequence => _sequence;

    /// <summary>Gives the player a weapon. Call before the first physics frame.</summary>
    public void Equip(WeaponDefinition weapon, Combatant owner, Encounter encounter)
    {
        ArgumentNullException.ThrowIfNull(weapon);
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(encounter);
        var id = owner.Id;
        _sequence = new AttackSequence(weapon, cost => encounter.TrySpendStamina(id, cost));
        _configuredSwing = 0;
        Arm(encounter, id, Team.Player);
    }

    /// <summary>
    /// Reads the attack actions and advances the timing; a swing that starts faces <paramref name="aim"/>.
    /// Called by the body every physics frame while the player is alive and not dodging. With
    /// <paramref name="acceptInput"/> false (while healing) presses are ignored but the timing, such as the combo
    /// window, still runs.
    /// </summary>
    public void Step(float deltaSeconds, Vector2 aim, bool acceptInput = true)
    {
        if (_sequence is null)
        {
            return;
        }

        // Both in one frame: the heavy attack wins.
        if (!acceptInput)
        {
            // No presses.
        }
        else if (Godot.Input.IsActionJustPressed(InputActionNames.HeavyAttack))
        {
            _sequence.Press(AttackKind.Heavy);
        }
        else if (Godot.Input.IsActionJustPressed(InputActionNames.Attack))
        {
            _sequence.Press(AttackKind.Light);
        }

        _sequence.Tick(deltaSeconds);
        if (_sequence.Current is { } attack && _sequence.SwingNumber != _configuredSwing)
        {
            _configuredSwing = _sequence.SwingNumber;
            BeginSwing(attack, aim);
        }

        ShowPhase(telegraph: false, active: _sequence.IsHitboxActive);
    }

    /// <summary>Stops any attack at once (death, or a dodge during recovery).</summary>
    public void Stop()
    {
        if (_sequence is null || !_sequence.IsAttacking)
        {
            return;
        }

        _sequence.Cancel();
        ShowPhase(telegraph: false, active: false);
    }
}
