using Game.Domain;
using Godot;

namespace Game;

/// <summary>Placeholder main scene: a 3D arena with the player in the middle and a fixed camera.</summary>
public partial class Main : Node3D
{
    public override void _Ready()
    {
        GD.Print($"{DomainInfo.GameTitle}: main scene ready");
    }
}
