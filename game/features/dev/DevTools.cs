using Game.App;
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
/// <item>The overlay shows the frame rate. Its text is developer text, so it isn't translated.</item>
/// <item><c>dev_respawn</c> (enemies) and <c>dev_camera_preset</c> are bound in the input map; their handlers
/// come with enemies (#33) and camera presets (#32).</item>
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

    public override void _Ready()
    {
        if (Services is null || !Services.IsDebug)
        {
            QueueFree();
            return;
        }

        var restartEvents = InputMap.ActionGetEvents(InputActionNames.DevRestart);
        _stats = new DevStatsText(restartEvents.Count > 0 ? restartEvents[0].AsText() : UnboundKeyText);

        // Dev tools keep working while the game is paused.
        ProcessMode = ProcessModeEnum.Always;
        Layer = OverlayLayer;
        _label = new Label
        {
            Name = "DevOverlay",
            AutoTranslateMode = AutoTranslateModeEnum.Disabled,
            Position = OverlayMargin,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        AddChild(_label);
    }

    public override void _Process(double delta)
    {
        if (_label is not null && _stats is not null && _stats.Update(delta, Engine.GetFramesPerSecond()))
        {
            _label.Text = _stats.Text;
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (_label is null || Services is null || !@event.IsActionPressed(InputActionNames.DevRestart))
        {
            return;
        }

        GetViewport().SetInputAsHandled();
        Services.Scenes.Reload();
    }
}
