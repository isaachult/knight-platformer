using Godot;

namespace Game.Features.Input;

/// <summary>Something aim assist can pull toward (an enemy).</summary>
public interface IAimTarget
{
    /// <summary>Where to aim, on the ground (y is ignored).</summary>
    Vector3 AimPoint { get; }

    /// <summary>Whether it can be aimed at now (alive, in play).</summary>
    bool CanBeAimedAt { get; }
}
