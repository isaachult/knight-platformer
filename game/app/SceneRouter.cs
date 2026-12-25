using System;
using System.Collections.Generic;
using System.Globalization;
using Game.Adapters;
using Game.Domain.Shared.Events;
using Game.Features.Errors;
using Godot;

namespace Game.App;

/// <summary>
/// Opens scenes: loads one, binds the services to its root, adds it, makes it the current scene and
/// frees the old one. Never uses <c>ChangeSceneToFile</c>, so the order is ours (decision 0007).
/// </summary>
public partial class SceneRouter : Node, ISceneNavigator
{
    // The cache keeps every visited scene loaded for the run on purpose (fine for now).
    private readonly Dictionary<string, PackedScene> _cache = new(StringComparer.Ordinal);
    private Services? _services;
    private EventBus? _bus;
    private string? _currentPath;
    private string? _pendingPath;

    /// <summary>Gives the router what it needs; call once before <see cref="GoTo"/>.</summary>
    public void Start(Services services, EventBus bus)
    {
        _services = services;
        _bus = bus;
    }

    /// <summary>
    /// Opens the scene at <paramref name="path"/> once the current frame's processing is done. Several calls
    /// in one frame (a double-tapped restart) open only the last path, once.
    /// </summary>
    public void GoTo(string path)
    {
        if (_services is null)
        {
            throw new InvalidOperationException("SceneRouter.Start must be called before GoTo.");
        }

        var alreadyQueued = _pendingPath is not null;
        _pendingPath = path;
        if (!alreadyQueued)
        {
            Callable.From(SwitchToPending).CallDeferred();
        }
    }

    /// <summary>
    /// Takes over a scene that is already running (started directly, for example with F6), so
    /// <see cref="Reload"/> works for it. Binds the services if the scene wants them.
    /// </summary>
    internal void Adopt(Node scene)
    {
        _currentPath = scene.SceneFilePath;
        if (scene is ISceneRoot root && _services is not null)
        {
            root.Bind(_services);
        }
    }

    /// <summary>Opens the current scene again from its file.</summary>
    public void Reload()
    {
        if (_currentPath is null)
        {
            throw new InvalidOperationException("There is no current scene to reload.");
        }

        GoTo(_currentPath);
    }

    /// <summary>
    /// Replaces the current scene with the error screen. Works without <see cref="Start"/> (there may be
    /// no services). Developer lines are shown only in debug builds. Quits with exit code 1 if the
    /// screen cannot be opened.
    /// </summary>
    public void ShowError(IReadOnlyList<string> lines)
    {
        Callable.From(() => OpenErrorScreen(lines)).CallDeferred();
    }

    private void OpenErrorScreen(IReadOnlyList<string> lines)
    {
        var packed = GD.Load<PackedScene>(Scenes.ErrorScreen);
        var screen = packed?.Instantiate<ErrorScreen>();
        if (screen is null)
        {
            // Its own log: there are no Services on the error path.
            new GodotGameLog().Error(string.Create(CultureInfo.InvariantCulture, $"Error screen could not be opened: {Scenes.ErrorScreen}"));
            GetTree().Quit(1);
            return;
        }

        screen.Present(lines, OS.IsDebugBuild());
        Replace(screen);
        GD.Print(string.Create(CultureInfo.InvariantCulture, $"scene: {Scenes.ErrorScreen} (error screen opened)"));
    }

    // The old scene leaves the tree before the new one enters: its _ExitTree (unsubscribing) runs first, and
    // the new root keeps its own name instead of being renamed for clashing with the old one (a reload).
    private void Replace(Node next)
    {
        var tree = GetTree();
        var old = tree.CurrentScene;
        if (old is not null)
        {
            old.GetParent()?.RemoveChild(old);
            old.QueueFree();
        }

        tree.Root.AddChild(next);
        tree.CurrentScene = next;
    }

    private void SwitchToPending()
    {
        var path = _pendingPath;
        _pendingPath = null;
        if (path is not null)
        {
            Switch(path);
        }
    }

    private void Switch(string path)
    {
        var services = _services!;
        var log = services.Log;

        if (!_cache.TryGetValue(path, out var packed))
        {
            packed = GD.Load<PackedScene>(path);
            if (packed is null)
            {
                log.Error(string.Create(CultureInfo.InvariantCulture, $"Scene not found: {path}"));
                return;
            }

            _cache[path] = packed;
        }

        var next = packed.Instantiate();
        if (next is null)
        {
            log.Error(string.Create(CultureInfo.InvariantCulture, $"Scene could not be instantiated: {path}"));
            return;
        }

        if (next is not ISceneRoot root)
        {
            log.Error(string.Create(CultureInfo.InvariantCulture, $"Scene root does not implement ISceneRoot: {path}"));
            next.QueueFree();
            return;
        }

        root.Bind(services);

        // Set before AddChild: the new scene's _EnterTree and _Ready run inside it.
        _currentPath = path;
        Replace(next);

        if (services.IsDebug)
        {
            log.Info(string.Create(CultureInfo.InvariantCulture, $"scene: {path} ({_bus!.SubscriberCount} subscribers)"));
        }
    }
}
