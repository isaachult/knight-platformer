using System;

namespace Game.Features.Player;

/// <summary>What the player's sprite shows.</summary>
public enum PlayerPose
{
    /// <summary>Standing still.</summary>
    Idle = 0,

    /// <summary>Moving: the bounding run.</summary>
    Run = 1,

    /// <summary>Swinging the weapon.</summary>
    Attack = 2,

    /// <summary>Dodging.</summary>
    Dodge = 3,

    /// <summary>Using a heal charge.</summary>
    Heal = 4,

    /// <summary>Dead.</summary>
    Down = 5,
}

/// <summary>Engine-free rules for the player's sprite: which pose, and how fast the run plays.</summary>
public static class PlayerPoses
{
    /// <summary>
    /// The pose for this frame. The first that applies wins: dead, dodging, healing, attacking, moving faster
    /// than <paramref name="runThreshold"/> (m/s), else idle.
    /// </summary>
    public static PlayerPose Choose(bool dead, bool dodging, bool healing, bool attacking, float speed, float runThreshold)
    {
        if (dead)
        {
            return PlayerPose.Down;
        }

        if (dodging)
        {
            return PlayerPose.Dodge;
        }

        if (healing)
        {
            return PlayerPose.Heal;
        }

        if (attacking)
        {
            return PlayerPose.Attack;
        }

        return speed > runThreshold ? PlayerPose.Run : PlayerPose.Idle;
    }

    /// <summary>
    /// The run's playback speed: 1 at <paramref name="fullSpeed"/>, in proportion below it, never under
    /// <paramref name="minimum"/> (so a slow walk still bounds), and 1 when there is no full speed.
    /// </summary>
    public static float RunSpeedScale(float speed, float fullSpeed, float minimum) =>
        fullSpeed <= 0f ? 1f : Math.Max(minimum, speed / fullSpeed);

    /// <summary>
    /// Whether the sprite (drawn facing right) is mirrored. A facing that is nearly straight up or down the
    /// screen (|x| at most <paramref name="deadZone"/>) keeps the previous answer, so it doesn't flicker.
    /// </summary>
    public static bool FacesLeft(float facingX, bool previous, float deadZone) =>
        facingX < -deadZone || (facingX <= deadZone && previous);
}
