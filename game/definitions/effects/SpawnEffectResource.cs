using Game.Domain.Combat.Effects;
using Game.Domain.Shared;
using Godot;

namespace Game.Definitions.Effects;

/// <summary>Spawns something (a projectile) at the effect's point, going its direction (<see cref="SpawnEffect"/>).</summary>
[GlobalClass]
public partial class SpawnEffectResource : EffectResource
{
    /// <summary>The ID of what to spawn, for example <c>projectile.yarn_ball</c>; a malformed ID is a content error.</summary>
    [Export]
    public string What { get; set; } = string.Empty;

    /// <inheritdoc />
    public override EffectDefinition ToDefinition() =>
        new SpawnEffect(ContentKey.TryParse(What, out var key) ? key : default);
}
