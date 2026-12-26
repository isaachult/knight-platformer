using System;
using System.Collections.Generic;
using System.Globalization;
using Game.Adapters;
using Game.App;
using Game.Domain.Combat;
using Game.Domain.Combat.Contracts;
using Game.Features.Enemies;
using Game.Features.Input;
using Game.Features.Player;
using Godot;

namespace Game.Features.Sandbox;

/// <summary>
/// A scripted fight for CI (<c>-- --scenario sandbox_smoke</c>), the stand-in for scene tests until GdUnit4: it
/// plays the gamepad (aims the right stick at the nearest enemy, walks up to it, attacks) for at most
/// <see cref="MaxFrames"/> physics frames. Along the way it uses every equipped skill once, holds the lure for a
/// while, and once the player is hurt it backs off and uses a heal charge (again after an interruption). It quits
/// with exit code 0 once the player has dealt damage (a <see cref="DamageDealt"/> event from the player), killed an
/// enemy (<see cref="EnemyKilled"/>), used each equipped skill, shone the lure and finished a heal charge, else 1.
/// If the player dies first it fails at once (a restart would start the scenario over and could loop until the
/// CI timeout). It depends on the sandbox content (<c>sandbox_settings.tres</c>): no enemies, or a much tougher
/// one, makes it fail. It prints one result line,
/// <c>scenario sandbox_smoke: passed|failed (...)</c>.
/// </summary>
/// <remarks>Test harness numbers (frames, distances), not design numbers.</remarks>
public partial class SandboxScenario : Node
{
    /// <summary>The scenario's name on the command line.</summary>
    public const string ScenarioName = "sandbox_smoke";

    private const int MaxFrames = 1500;
    private const int AttackEveryFrames = 10;
    private const int FirstSkillFrame = 20;
    private const int SkillEveryFrames = 15;
    private const int LureFromFrame = 30;
    private const int LureUntilFrame = 90;
    private const int HealRetryFrames = 20;
    // Stop walking this close (centre to centre): inside the sword's reach of a big enemy's hurtbox.
    private const float CloseEnough = 1.8f;

    private static readonly StringName[] DrivenActions =
    [
        InputActionNames.AimLeft, InputActionNames.AimRight, InputActionNames.AimUp, InputActionNames.AimDown,
        InputActionNames.MoveLeft, InputActionNames.MoveRight, InputActionNames.MoveUp, InputActionNames.MoveDown,
        InputActionNames.Attack, InputActionNames.Skill1, InputActionNames.Skill2, InputActionNames.Lure,
        InputActionNames.UseHealCharge,
    ];

    private static readonly StringName[] SkillActions = [InputActionNames.Skill1, InputActionNames.Skill2];

    private readonly List<IDisposable> _subscriptions = [];
    private int _frame;
    private int _playerHits;
    private int _playerHurt;
    private int _kills;
    private bool _playerDied;
    private int _skillsUsed;
    private bool _lureShone;
    private bool _healed;
    private bool _done;

    /// <summary>The game services (bus, input devices).</summary>
    public Services Services { get; set; } = null!;

    /// <summary>The player's body.</summary>
    public PlayerBody Player { get; set; } = null!;

    /// <summary>The player's combatant ID.</summary>
    public CombatantId PlayerId { get; set; }

    /// <summary>The player's combatant (health, to know when to heal).</summary>
    public Combatant PlayerCombatant { get; set; } = null!;

    /// <summary>The enemies in the arena (the list the sandbox keeps).</summary>
    public IReadOnlyList<EnemyBody> Enemies { get; set; } = [];

    public override void _EnterTree()
    {
        _subscriptions.Add(Services.Events.Subscribe<DamageDealt>(OnDamage));
        _subscriptions.Add(Services.Events.Subscribe<EnemyKilled>(_ => _kills++));
        _subscriptions.Add(Services.Events.Subscribe<PlayerDied>(_ => _playerDied = true));
    }

    public override void _ExitTree()
    {
        foreach (var subscription in _subscriptions)
        {
            subscription.Dispose();
        }

        _subscriptions.Clear();
        ReleaseAll();
    }

    public override void _Ready()
    {
        // Aim with the right stick: the cursor doesn't exist headless.
        _ = Services.InputDevices.ObservePress(InputDevice.Controller);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_done)
        {
            return;
        }

        _frame++;
        Observe();
        if (_playerHits > 0 && _kills > 0 && _skillsUsed == EquippedSkillMask() && _lureShone && _healed)
        {
            Finish(passed: true);
            return;
        }

        if (_playerDied || _frame >= MaxFrames)
        {
            Finish(passed: false);
            return;
        }

        Drive();
    }

    private void Drive()
    {
        var target = NearestEnemy();
        ReleaseAll();
        if (target is null)
        {
            return;
        }

        var offset = target.GlobalPosition.ToPlane() - Player.GlobalPosition.ToPlane();
        var direction = offset.Normalized();
        Press(InputActionNames.AimRight, InputActionNames.AimLeft, direction.X);
        Press(InputActionNames.AimDown, InputActionNames.AimUp, direction.Y);
        if (_frame >= LureFromFrame && _frame < LureUntilFrame)
        {
            Godot.Input.ActionPress(InputActionNames.Lure);
        }

        if (WantsToHeal())
        {
            // Back away from the nearest enemy and (re)start a heal charge; no attacks meanwhile.
            Press(InputActionNames.MoveRight, InputActionNames.MoveLeft, -direction.X);
            Press(InputActionNames.MoveDown, InputActionNames.MoveUp, -direction.Y);
            if (Player.HealCharges is { IsUsing: false } && _frame % HealRetryFrames == 0)
            {
                Godot.Input.ActionPress(InputActionNames.UseHealCharge);
            }

            return;
        }

        if (offset.Length() > CloseEnough)
        {
            Press(InputActionNames.MoveRight, InputActionNames.MoveLeft, direction.X);
            Press(InputActionNames.MoveDown, InputActionNames.MoveUp, direction.Y);
        }

        UseNextSkill();
        if (_frame % AttackEveryFrames == 0)
        {
            Godot.Input.ActionPress(InputActionNames.Attack);
        }
    }

    // One unused, equipped skill every SkillEveryFrames, starting at FirstSkillFrame.
    private void UseNextSkill()
    {
        if (Player.Skills is not { } skills || _frame < FirstSkillFrame || (_frame - FirstSkillFrame) % SkillEveryFrames != 0)
        {
            return;
        }

        for (var i = 0; i < skills.Count && i < SkillActions.Length; i++)
        {
            if (skills[i] is not null && (_skillsUsed & (1 << i)) == 0)
            {
                Godot.Input.ActionPress(SkillActions[i]);
                return;
            }
        }
    }

    private bool WantsToHeal() =>
        !_healed && !PlayerCombatant.IsDead && PlayerCombatant.Health < PlayerCombatant.MaxHealth;

    // Reads the player's state: a skill on cooldown was used, a shining lure shone, a spent charge healed.
    private void Observe()
    {
        if (Player.Skills is { } skills)
        {
            for (var i = 0; i < skills.Count && i < SkillActions.Length; i++)
            {
                if (skills[i] is not null && skills.Readiness(i) < 1f)
                {
                    _skillsUsed |= 1 << i;
                }
            }
        }

        _lureShone |= Player.Lure is { IsShining: true };
        _healed |= Player.HealCharges is { } charges && charges.Count < charges.Max;
    }

    // The slots the scenario must use: every equipped one it has an action for.
    private int EquippedSkillMask()
    {
        var mask = 0;
        if (Player.Skills is { } skills)
        {
            for (var i = 0; i < skills.Count && i < SkillActions.Length; i++)
            {
                if (skills[i] is not null)
                {
                    mask |= 1 << i;
                }
            }
        }

        return mask;
    }

    private EnemyBody? NearestEnemy()
    {
        EnemyBody? nearest = null;
        var best = float.MaxValue;
        foreach (var enemy in Enemies)
        {
            if (!IsInstanceValid(enemy) || enemy.Combatant is not { IsDead: false })
            {
                continue;
            }

            var distance = enemy.GlobalPosition.DistanceTo(Player.GlobalPosition);
            if (distance < best)
            {
                best = distance;
                nearest = enemy;
            }
        }

        return nearest;
    }

    private static void Press(StringName positive, StringName negative, float amount)
    {
        if (amount > 0f)
        {
            Godot.Input.ActionPress(positive, amount);
        }
        else if (amount < 0f)
        {
            Godot.Input.ActionPress(negative, -amount);
        }
    }

    private static void ReleaseAll()
    {
        foreach (var action in DrivenActions)
        {
            Godot.Input.ActionRelease(action);
        }
    }

    private void OnDamage(DamageDealt damage)
    {
        if (damage.Attacker == PlayerId)
        {
            _playerHits++;
        }
        else if (damage.Target == PlayerId)
        {
            _playerHurt++;
        }
    }

    private void Finish(bool passed)
    {
        _done = true;
        ReleaseAll();
        GD.Print(string.Create(
            CultureInfo.InvariantCulture,
            $"scenario {ScenarioName}: {(passed ? "passed" : "failed")} (frame {_frame}, player hits {_playerHits}, player hurt {_playerHurt}, kills {_kills}, skills {_skillsUsed}/{EquippedSkillMask()}, lure {_lureShone}, healed {_healed}{(_playerDied ? ", player died" : string.Empty)})"));
        GetTree().Quit(passed ? 0 : 1);
    }
}
