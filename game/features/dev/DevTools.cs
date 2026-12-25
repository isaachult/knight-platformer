using Game.App;
using Game.Domain.Combat;
using Game.Features.Camera;
using Godot;

namespace Game.Features.Dev;

/// <summary>
/// Developer shortcuts and the dev overlay for a scene (the sandbox). Debug builds only: in a release build
/// it frees itself, so the dev actions do nothing. Add it from the scene's root with its
/// <see cref="Services"/>.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item><c>dev_restart</c> starts the current scene over (through <see cref="ISceneNavigator.Reload"/>).</item>
/// <item><c>dev_camera_preset</c> switches <see cref="Camera"/> to its next preset.</item>
/// <item>The overlay shows the frame rate, the camera preset and the player's health, stamina and dodge state. Its
/// text is developer text, so it isn't translated.</item>
/// <item><c>dev_respawn</c> calls <see cref="RespawnEnemies"/> (the scene removes its enemies and spawns them again).</item>
/// </list>
/// </remarks>
public partial class DevTools : CanvasLayer
{
    // Above every game layer, so the overlay is never hidden.
    private const int OverlayLayer = 100;
    private const string UnboundKeyText = "unbound";
    private static readonly Vector2 OverlayMargin = new(8, 8);

    private DevStatsText? _stats;
    private Label? _label;

    /// <summary>The game's services; set before the node enters the tree. Without them the node frees itself.</summary>
    public Services? Services { get; set; }

    /// <summary>The scene's camera, for <c>dev_camera_preset</c> and the overlay; optional.</summary>
    public CameraRig? Camera { get; set; }

    /// <summary>The player's combatant, for health and stamina in the overlay; optional.</summary>
    public Combatant? Player { get; set; }

    /// <summary>What <c>dev_respawn</c> does; nothing when unset.</summary>
    public System.Action? RespawnEnemies { get; set; }

    public override void _Ready()
    {
        if (Services is null || !Services.IsDebug)
        {
            QueueFree();
            return;
        }

        _stats = new DevStatsText(KeyText(InputActionNames.DevRestart), KeyText(InputActionNames.DevCameraPreset));

        // Dev tools keep working while the game is paused.
        ProcessMode = ProcessModeEnum.Always;
        Layer = OverlayLayer;
        // Top right, so it stays clear of the HUD (top left).
        _label = new Label
        {
            Name = "DevOverlay",
            AutoTranslateMode = AutoTranslateModeEnum.Disabled,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            HorizontalAlignment = HorizontalAlignment.Right,
            GrowHorizontal = Control.GrowDirection.Begin,
        };
        AddChild(_label);
        _label.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight, Control.LayoutPresetMode.Minsize, (int)OverlayMargin.X);
    }

    public override void _Process(double delta)
    {
        if (_label is null || _stats is null)
        {
            return;
        }

        _stats.CameraPreset = Camera?.PresetName ?? string.Empty;
        if (Player is not null)
        {
            _stats.SetPlayer(Player.Health, Player.MaxHealth, Player.Stamina, Player.MaxStamina, Player.IsDodging, Player.IsInvulnerable);
        }

        if (_stats.Update(delta, Engine.GetFramesPerSecond()))
        {
            _label.Text = _stats.Text;
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (_label is null || Services is null)
        {
            return;
        }

        if (@event.IsActionPressed(InputActionNames.DevRestart))
        {
            GetViewport().SetInputAsHandled();
            Services.Scenes.Reload();
        }
        else if (RespawnEnemies is not null && @event.IsActionPressed(InputActionNames.DevRespawn))
        {
            GetViewport().SetInputAsHandled();
            RespawnEnemies();
        }
        else if (Camera is not null && @event.IsActionPressed(InputActionNames.DevCameraPreset))
        {
            GetViewport().SetInputAsHandled();
            Camera.NextPreset();
        }
    }

    private static string KeyText(StringName action)
    {
        var events = InputMap.ActionGetEvents(action);
        return events.Count > 0 ? events[0].AsText() : UnboundKeyText;
    }
}
