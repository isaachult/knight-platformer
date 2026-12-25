using Godot;

namespace Game.Definitions.Combat;

/// <summary>
/// How hits feel: knockback fade, hit flash, hitstop, camera shake and damage numbers. The one instance is
/// <c>res://content/combat/hit_feedback.tres</c>. Numbers are left at C# defaults; the .tres decides.
/// </summary>
[GlobalClass]
public partial class HitFeedbackSettingsResource : Resource
{
    /// <summary>How fast a knockback push fades (a hit's knockback strength is its starting speed in m/s).</summary>
    [Export(PropertyHint.Range, "0,1,0.01,suffix:s")]
    public float KnockbackHalfLife { get; set; }

    /// <summary>How long a hit model flashes.</summary>
    [Export(PropertyHint.Range, "0,0.5,0.01,suffix:s")]
    public float FlashSeconds { get; set; }

    /// <summary>The flash colour, laid over the model (alpha is its strength).</summary>
    [Export]
    public Color FlashColor { get; set; }

    /// <summary>Hitstop when the player lands a hit: the game slows for this long (real time).</summary>
    [Export(PropertyHint.Range, "0,0.3,0.005,suffix:s")]
    public float HitstopSeconds { get; set; }

    /// <summary>Hitstop when the player is hit.</summary>
    [Export(PropertyHint.Range, "0,0.3,0.005,suffix:s")]
    public float HurtHitstopSeconds { get; set; }

    /// <summary>The game speed during hitstop (above 0: a zero physics step breaks movement).</summary>
    [Export(PropertyHint.Range, "0.01,1,0.01")]
    public float HitstopTimeScale { get; set; }

    /// <summary>Camera shake trauma when the player lands a hit.</summary>
    [Export(PropertyHint.Range, "0,1,0.01")]
    public float HitShake { get; set; }

    /// <summary>Camera shake trauma when the player is hit.</summary>
    [Export(PropertyHint.Range, "0,1,0.01")]
    public float HurtShake { get; set; }

    /// <summary>How many damage numbers can show at once (the oldest is reused).</summary>
    [Export(PropertyHint.Range, "1,64,1")]
    public int NumberPoolSize { get; set; }

    /// <summary>How long a damage number shows.</summary>
    [Export(PropertyHint.Range, "0.1,3,0.05,suffix:s")]
    public float NumberSeconds { get; set; }

    /// <summary>How high above the target's feet a number starts, for a standard-size body (scaled by size).</summary>
    [Export(PropertyHint.Range, "0,5,0.05,suffix:m")]
    public float NumberHeight { get; set; }

    /// <summary>How far a number rises over its life.</summary>
    [Export(PropertyHint.Range, "0,5,0.05,suffix:m")]
    public float NumberRise { get; set; }

    /// <summary>Font size of damage numbers, at the base resolution.</summary>
    [Export(PropertyHint.Range, "8,96,1")]
    public int NumberFontSize { get; set; }

    /// <summary>Colour of damage dealt to enemies.</summary>
    [Export]
    public Color NumberColor { get; set; }

    /// <summary>Colour of damage taken by the player.</summary>
    [Export]
    public Color HurtNumberColor { get; set; }
}
