using Godot;

namespace Game.Adapters;

/// <summary>
/// Converts between the domain's plane vectors (<see cref="System.Numerics.Vector2"/>) and Godot's
/// 3D vectors. Convention: domain (x, y) is Godot (x, 0, z), so domain +y is Godot +z. The camera
/// looks toward -Z, so domain +y points down the screen. Gameplay happens at height 0.
/// </summary>
public static class PlaneVectors
{
    /// <summary>Puts a domain plane vector on the ground: (x, y) becomes (x, 0, y).</summary>
    public static Vector3 ToGodot(this System.Numerics.Vector2 v) => new(v.X, 0f, v.Y);

    /// <summary>Takes a Godot vector's plane part: (x, y, z) becomes (x, z). The height is dropped.</summary>
    public static System.Numerics.Vector2 ToNumerics(this Vector3 v) => new(v.X, v.Z);

    /// <summary>Takes a Godot vector's plane part as a Godot <see cref="Vector2"/>: (x, y, z) becomes (x, z).</summary>
    public static Vector2 ToPlane(this Vector3 v) => new(v.X, v.Z);

    /// <summary>A domain plane vector as a Godot plane vector (same x and y).</summary>
    public static Vector2 ToPlane(this System.Numerics.Vector2 v) => new(v.X, v.Y);

    /// <summary>A Godot plane vector as a domain vector (the same two numbers).</summary>
    public static System.Numerics.Vector2 ToNumerics(this Vector2 v) => new(v.X, v.Y);

    /// <summary>Puts a Godot plane vector on the ground: (x, y) becomes (x, 0, y).</summary>
    public static Vector3 FromPlane(this Vector2 v) => new(v.X, 0f, v.Y);
}
