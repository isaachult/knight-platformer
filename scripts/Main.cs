using Game.Domain;
using Godot;

namespace Game;

/// <summary>Placeholder main scene: an empty arena with the mouse knight in the middle.</summary>
public partial class Main : Node2D
{
    public override void _Ready()
    {
        GD.Print($"{DomainInfo.GameTitle}: main scene ready");
    }
}
