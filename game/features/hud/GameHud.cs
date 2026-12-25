using System;
using System.Globalization;
using Game.Domain.Combat;
using Godot;

namespace Game.Features.Hud;

/// <summary>
/// The in-game HUD: the player's health (bar and numbers) and stamina (bar), and a message when the player is
/// defeated. Plain <see cref="Control"/> nodes, scaled with the window by the project's <c>canvas_items</c>
/// stretch; captions are translation keys (<c>ui.hud.*</c>). Reads the tracked combatant every frame; the
/// health text is rebuilt only when health changes.
/// </summary>
public partial class GameHud : CanvasLayer
{
    private Combatant? _player;
    private int _shownHealth = -1;
    private int _shownMaxHealth = -1;

    /// <summary>The health bar.</summary>
    [Export]
    public ProgressBar HealthBar { get; set; } = null!;

    /// <summary>The health numbers (<c>60 / 100</c>).</summary>
    [Export]
    public Label HealthText { get; set; } = null!;

    /// <summary>The stamina bar.</summary>
    [Export]
    public ProgressBar StaminaBar { get; set; } = null!;

    /// <summary>Shown while the player is defeated.</summary>
    [Export]
    public Control DefeatedMessage { get; set; } = null!;

    /// <summary>Shows <paramref name="player"/>'s health and stamina.</summary>
    public void Track(Combatant player)
    {
        ArgumentNullException.ThrowIfNull(player);
        _player = player;
        _shownHealth = -1;
    }

    public override void _Ready()
    {
        if (HealthBar is null || HealthText is null || StaminaBar is null || DefeatedMessage is null)
        {
            GD.PushError("GameHud: HealthBar, HealthText, StaminaBar and DefeatedMessage must be set in the scene.");
            SetProcess(false);
            return;
        }

        DefeatedMessage.Visible = false;
    }

    public override void _Process(double delta)
    {
        if (_player is null)
        {
            return;
        }

        var health = _player.Health;
        var maxHealth = _player.MaxHealth;
        if (health != _shownHealth || maxHealth != _shownMaxHealth)
        {
            _shownHealth = health;
            _shownMaxHealth = maxHealth;
            HealthBar.MaxValue = Math.Max(1, maxHealth);
            HealthBar.Value = health;
            HealthText.Text = string.Create(CultureInfo.InvariantCulture, $"{health} / {maxHealth}");
        }

        StaminaBar.MaxValue = Math.Max(1f, _player.MaxStamina);
        StaminaBar.Value = _player.Stamina;
        DefeatedMessage.Visible = _player.IsDead;
    }
}
