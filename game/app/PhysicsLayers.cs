namespace Game.App;

/// <summary>
/// The 3D physics layers as bit masks. Named in <c>project.godot</c> (<c>[layer_names]</c>); keep both in step.
/// </summary>
public static class PhysicsLayers
{
    /// <summary>Layer 1: floors, walls and bodies.</summary>
    public const uint World = 1u << 0;

    /// <summary>Layer 3: hitboxes (areas that deal damage).</summary>
    public const uint Hitboxes = 1u << 2;

    /// <summary>Layer 4: hurtboxes (areas that receive damage).</summary>
    public const uint Hurtboxes = 1u << 3;
}
