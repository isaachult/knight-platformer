using System.Globalization;
using Game.App;
using Game.Domain;
using Game.Features.Dev;
using Godot;

namespace Game.Features.Sandbox;

/// <summary>
/// The POC 1 test arena: a 3D arena with the player in the middle and a fixed camera, plus the dev tools
/// (<see cref="DevTools"/>, debug builds only).
/// </summary>
public partial class SandboxScene : Node3D, ISceneRoot
{
    private Services? _services;

    /// <inheritdoc />
    public void Bind(Services services) => _services = services;

    public override void _EnterTree()
    {
        // Not bound when the scene runs alone (F6): fall back to the composition root's services.
        _services ??= GameRoot.Services;
    }

    public override void _Ready()
    {
        if (_services is { IsDebug: true })
        {
            AddChild(new DevTools { Name = nameof(DevTools), Services = _services });
        }

        GD.Print(string.Create(CultureInfo.InvariantCulture, $"{DomainInfo.GameTitle}: main scene ready (sandbox)"));
    }
}
