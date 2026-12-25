using System.Numerics;

namespace Game.Domain.Combat.Enemies;

/// <summary>
/// A lure pulling an enemy this frame: where the point is, and how long the enemy stays distracted once the pull
/// stops. The lure feature decides who is pulled (by tag and radius); the brain only follows.
/// </summary>
/// <param name="Point">The lure point on the ground plane.</param>
/// <param name="DistractSeconds">After the pull ends, how long the enemy stands confused before it notices targets again.</param>
public readonly record struct LurePull(Vector2 Point, float DistractSeconds);
