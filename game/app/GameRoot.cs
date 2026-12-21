using System;
using System.Collections.Generic;
using System.Globalization;
using Game.Adapters;
using Game.Definitions;
using Game.Domain.Content;
using Game.Domain.Shared.Events;
using Godot;

namespace Game.App;

/// <summary>
/// The game's one autoload and composition root: loads and validates content, then builds the
/// services. With <c>-- --validate-content</c> it only reports and quits (exit code 1 on errors).
/// </summary>
public partial class GameRoot : Node
{
    private const string ValidateFlag = "--validate-content";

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
        var result = ContentLoader.Load(ContentTypes.All);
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

        if (Array.IndexOf(OS.GetCmdlineUserArgs(), ValidateFlag) >= 0)
        {
            var count = result.Content?.Registry.Count ?? 0;
            GD.Print(string.Create(CultureInfo.InvariantCulture, $"content: {count} items, {result.ErrorCount} errors, {result.WarningCount} warnings"));
            GetTree().Quit(result.ErrorCount > 0 ? 1 : 0);
            return;
        }

        if (result.Content is null || (OS.IsDebugBuild() && result.HasErrors))
        {
            log.Error("Content is invalid; refusing to start. Fix the errors above.");
            _startupErrors = [.. errorLines];
            return;
        }

        var isDebug = OS.IsDebugBuild();
        _bus = new EventBus(new EventBusOptions { IsDebug = isDebug, MaxEventsPerDrain = result.Content.Config.MaxEventsPerDrain }, log);
        Services = new Services(result.Content.Config, result.Content.Registry, log, _bus, isDebug);
    }

    public override void _Ready()
    {
        if (Services is null || _bus is null)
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

        _router = new SceneRouter();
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
