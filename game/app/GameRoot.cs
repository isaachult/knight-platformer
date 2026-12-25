using System;
using System.Collections.Generic;
using System.Globalization;
using Game.Adapters;
using Game.Definitions;
using Game.Definitions.Input;
using Game.Domain.Content;
using Game.Domain.Shared.Events;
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

    // Godot's import output for localization/en.csv (see en.csv.import). Registered here rather than
    // under [internationalization] in project.godot: on a fresh checkout the first import reads that
    // setting before the file exists and logs errors.
    private static readonly string[] TranslationPaths = ["res://localization/en.en.translation"];

    private SceneRouter? _router;
    private EventBus? _bus;
    private string[]? _startupErrors;

    /// <summary>
    /// The services, once content loaded. The <see cref="SceneRouter"/> hands them to each scene
    /// through <see cref="ISceneRoot.Bind"/>; this is only a fallback for a scene run on its own (F6)
    /// or code that can't be handed them. Prefer passing <see cref="App.Services"/> explicitly.
    /// Null when startup was refused (invalid content): the router then opens the error screen instead
    /// of a game scene. Scenes must check for null before using it.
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
        var errorLines = new List<string>();
        foreach (var path in TranslationPaths)
        {
            if (ResourceLoader.Load(path) is Translation translation)
            {
                TranslationServer.AddTranslation(translation);
            }
            else
            {
                var text = string.Create(CultureInfo.InvariantCulture, $"{path}: translation failed to load (run an import).");
                log.Error(text);
                errorLines.Add(text);
            }
        }

        var result = ContentLoader.Load(ContentTypes.All, ContentTypes.Required);
        foreach (var issue in result.Issues)
        {
            var text = string.Create(CultureInfo.InvariantCulture, $"{issue.Source}: {issue.Message}");
            if (issue.Severity == ContentIssueSeverity.Error)
            {
                log.Error(text);
                errorLines.Add(text);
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
            && inputSettings.MouseMotionThreshold >= 0f
            && inputSettings.AimAssist.IsValid;
        if (!inputSettingsValid)
        {
            var text = string.Create(CultureInfo.InvariantCulture, $"{InputSettingsPath} must load, with a finite, non-negative mouse motion threshold and aim assist values in range (cone 0-180°, range 0 or more, strength 0-1).");
            log.Error(text);
            errorLines.Add(text);
        }

        if (Array.IndexOf(OS.GetCmdlineUserArgs(), ValidateFlag) >= 0)
        {
            var count = result.Content?.Registry.Count ?? 0;
            var errors = result.ErrorCount + (inputSettingsValid ? 0 : 1);
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"content: {count} items, {errors} errors, {result.WarningCount} warnings"));
            GetTree().Quit(errors > 0 ? 1 : 0);
            return;
        }

        if (result.Content is null || (OS.IsDebugBuild() && result.HasErrors) || !inputSettingsValid)
        {
            log.Error("Content is invalid; refusing to start. Fix the errors above.");
            _startupErrors = [.. errorLines];
            return;
        }

        // All stick actions share one deadzone, so move_left's stands for them (the parity test
        // guarantees the action exists).
        var stickThreshold = InputMap.ActionGetDeadzone(InputActionNames.MoveLeft);
        var devices = new InputDeviceTracker(inputSettings!.MouseMotionThreshold, stickThreshold);
        var isDebug = OS.IsDebugBuild();
        _bus = new EventBus(new EventBusOptions { IsDebug = isDebug, MaxEventsPerDrain = result.Content.Config.MaxEventsPerDrain }, log);
        // Created here so Services can hold it; it joins the tree in _Ready.
        _router = new SceneRouter();
        Services = new Services(result.Content.Config, result.Content.Registry, log, _bus, devices, inputSettings!.AimAssist, _router, isDebug);
    }

    public override void _Ready()
    {
        if (Services is null || _bus is null || _router is null)
        {
            // Startup was refused (or this is a --validate-content run, which has nothing to open).
            // The boot scene stays until the router swaps in the error screen.
            if (_startupErrors is not null)
            {
                _router = new SceneRouter();
                AddChild(_router);
                _router.ShowError(_startupErrors);
            }

            return;
        }

        AddChild(new InputDevices { Name = nameof(InputDevices), Tracker = Services.InputDevices });

        AddChild(_router);

        _router.Start(Services, _bus);
        // CurrentScene isn't set yet while an autoload's _Ready runs.
        Callable.From(StartFirstScene).CallDeferred();
    }

    private void StartFirstScene()
    {
        // Only from the boot scene: running another scene directly (F6) must not be replaced.
        var current = GetTree().CurrentScene;
        if (current?.SceneFilePath == Scenes.Boot)
        {
            _router!.GoTo(Scenes.Sandbox);
        }
        else if (current is not null)
        {
            // A scene run directly (F6): let the router know it, so Reload works.
            _router!.Adopt(current);
        }
    }
}
