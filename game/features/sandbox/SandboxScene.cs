using System.Globalization;
using Game.App;
using Game.Domain;
using Godot;

namespace Game.Features.Sandbox;

/// <summary>Placeholder first scene: a 3D arena with the player in the middle and a fixed camera.</summary>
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
        GD.Print(string.Create(CultureInfo.InvariantCulture, $"{DomainInfo.GameTitle}: main scene ready (sandbox)"));
    }
}
