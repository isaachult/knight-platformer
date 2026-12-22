using System;
using System.Globalization;
using Game.Adapters;
using Game.Definitions;
using Game.Definitions.Input;
using Game.Domain.Content;
using Game.Features.Input;
using Godot;

namespace Game.App;

/// <summary>
/// The game's one autoload and composition root: loads and validates content, then builds the
/// services. With <c>-- --validate-content</c> it only reports and quits (exit code 1 on errors).
/// </summary>
public partial class GameRoot : Node
{
    private const string ValidateFlag = "--validate-content";
    private const string InputSettingsPath = "res://content/input/input_settings.tres";

    /// <summary>
    /// The services, once content loaded. A fallback for code that can't be handed them (for
    /// example a scene's <c>_Ready</c>); prefer passing <see cref="App.Services"/> explicitly.
    /// Null when startup was refused (invalid content): <c>Quit</c> only takes effect at the end of
    /// the frame, so the main scene still loads. Scenes must check for null before using it.
    /// </summary>
    public static Services? Services { get; private set; }

    public override void _EnterTree()
    {
        // Content and logs must not depend on the player's locale.
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;

        var log = new GodotGameLog();
        var result = ContentLoader.Load(ContentTypes.All, ContentTypes.Required);
        foreach (var issue in result.Issues)
        {
            var text = string.Create(CultureInfo.InvariantCulture, $"{issue.Source}: {issue.Message}");
            if (issue.Severity == ContentIssueSeverity.Error)
            {
                log.Error(text);
            }
            else
            {
                log.Warning(text);
            }
        }

        // ResourceLoader + `as`, not GD.Load<T>: a stale script uid would make the generic cast throw.
        var inputSettings = ResourceLoader.Load(InputSettingsPath) as InputSettingsResource;
        var inputSettingsValid = inputSettings is not null
            && float.IsFinite(inputSettings.MouseMotionThreshold)
            && inputSettings.MouseMotionThreshold >= 0f;
        if (!inputSettingsValid)
        {
            log.Error(string.Create(CultureInfo.InvariantCulture, $"{InputSettingsPath} must load and have a finite, non-negative mouse motion threshold."));
        }

        if (Array.IndexOf(OS.GetCmdlineUserArgs(), ValidateFlag) >= 0)
        {
            var count = result.Content?.Registry.Count ?? 0;
            var errors = result.ErrorCount + (inputSettingsValid ? 0 : 1);
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"content: {count} items, {errors} errors, {result.WarningCount} warnings"));
            GetTree().Quit(errors > 0 ? 1 : 0);
            return;
        }

        if (result.Content is null || (OS.IsDebugBuild() && result.HasErrors))
        {
            // TODO(#135): show an error scene instead of quitting. Until then Services stays null and the
            // main scene still loads for the rest of this frame, so it must check Services before use.
            log.Error("Content is invalid; refusing to start. Fix the errors above.");
            GetTree().Quit(1);
            return;
        }

        if (!inputSettingsValid)
        {
            GetTree().Quit(1);
            return;
        }

        // All stick actions share one deadzone, so move_left's stands for them (the parity test
        // guarantees the action exists).
        var stickThreshold = InputMap.ActionGetDeadzone(InputActionNames.MoveLeft);
        var devices = new InputDeviceTracker(inputSettings!.MouseMotionThreshold, stickThreshold);
        Services = new Services(result.Content.Config, result.Content.Registry, log, devices);
    }

    public override void _Ready()
    {
        if (Services is null)
        {
            return;
        }

        AddChild(new InputDevices { Name = nameof(InputDevices), Tracker = Services.InputDevices });
    }
}
