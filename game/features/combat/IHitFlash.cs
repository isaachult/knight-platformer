using Godot;

namespace Game.Features.Combat;

/// <summary>
/// A model part that shows the hit flash itself, for parts a material overlay can't flash (a sprite: the overlay
/// would cover its whole quad). <see cref="HitFeedback"/> finds these under a watched model next to its meshes.
/// </summary>
public interface IHitFlash
{
    /// <summary>Starts the flash in <paramref name="color"/>, or ends it when null.</summary>
    void SetFlash(Color? color);
}
