using Game.Adapters;
using Godot;

namespace Game.Features.Player;

/// <summary>
/// The lure's point on the ground: a small glowing disc, shown while the lure shines. Top level, so it doesn't turn
/// with the player. A placeholder look (an unshaded emissive disc) until there is art.
/// </summary>
public partial class LureDot : MeshInstance3D
{
    private const float Radius = 0.15f;

    // Just above the floor, so it doesn't flicker against it.
    private const float Lift = 0.02f;

    /// <summary>Builds the disc, hidden.</summary>
    public LureDot()
    {
        TopLevel = true;
        Visible = false;
        CastShadow = ShadowCastingSetting.Off;
        Mesh = new CylinderMesh { TopRadius = Radius, BottomRadius = Radius, Height = 0.01f, RadialSegments = 24, Rings = 1 };
        MaterialOverride = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            AlbedoColor = new Color(1f, 0.1f, 0.1f),
            EmissionEnabled = true,
            Emission = new Color(1f, 0.1f, 0.1f),
        };
    }

    /// <summary>Shows the disc at <paramref name="point"/> (domain plane), or hides it.</summary>
    public void ShowAt(bool shining, System.Numerics.Vector2 point)
    {
        if (!shining)
        {
            Visible = false;
            return;
        }

        GlobalPosition = point.ToGodot() + (Vector3.Up * Lift);
        if (!Visible)
        {
            // It appears where it is now, without gliding from where it last went out.
            Visible = true;
            ResetPhysicsInterpolation();
        }
    }
}
