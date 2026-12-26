using Game.Domain.Combat.Weapons;
using Game.Features.Combat;
using Godot;

namespace Game.Features.Player;

/// <summary>
/// The player's frame-by-frame sprite: an <see cref="AnimatedSprite3D"/> facing the camera, mirrored to face left or
/// right, playing one animation per <see cref="PlayerPose"/> (still frames, no tweening). The attack's frame follows
/// the attack phase, and the run plays faster or slower with the speed. A second sprite holds white silhouettes of
/// the same frames and replaces the first during the hit flash. The frames come from
/// <c>tools/make_placeholder_mouse.py</c>.
/// </summary>
public partial class PlayerSprite : Node3D, IHitFlash
{
    private static readonly StringName Idle = "idle";
    private static readonly StringName Run = "run";
    private static readonly StringName Attack = "attack";
    private static readonly StringName Dodge = "dodge";
    private static readonly StringName Heal = "heal";
    private static readonly StringName Down = "down";

    private PlayerPose _pose = PlayerPose.Idle;
    private bool _facesLeft;
    private bool _flashing;

    /// <summary>The sprite with the normal frames.</summary>
    [Export]
    public AnimatedSprite3D Frames { get; set; } = null!;

    /// <summary>The sprite with the silhouette frames (same animations and frame counts), shown during the flash.</summary>
    [Export]
    public AnimatedSprite3D Flash { get; set; } = null!;

    /// <summary>Below this speed (m/s) the sprite stands idle instead of running.</summary>
    [Export]
    public float RunThreshold { get; set; } = 0.3f;

    /// <summary>The run never plays slower than this share of its speed, so a slow walk still bounds.</summary>
    [Export(PropertyHint.Range, "0,1,0.05")]
    public float MinRunSpeedScale { get; set; } = 0.5f;

    /// <summary>How far from straight up or down the screen the facing must be before the sprite turns.</summary>
    [Export(PropertyHint.Range, "0,1,0.05")]
    public float TurnDeadZone { get; set; } = 0.15f;

    public override void _Ready()
    {
        if (Frames is null || Flash is null)
        {
            GD.PushError($"{Name}: {nameof(Frames)} and {nameof(Flash)} must be set.");
            SetPhysicsProcess(false);
            return;
        }

        Flash.Visible = false;
        Frames.Play(Idle);
    }

    /// <summary>Shows this frame's pose.</summary>
    /// <param name="pose">The pose (from <see cref="PlayerPoses.Choose"/>).</param>
    /// <param name="phase">The attack's phase; picks the attack frame.</param>
    /// <param name="facingX">The facing's x (screen right is +).</param>
    /// <param name="speed">The body's speed (m/s).</param>
    /// <param name="fullSpeed">The move speed at which the run plays at its own rate.</param>
    public void Show(PlayerPose pose, AttackPhase phase, float facingX, float speed, float fullSpeed)
    {
        if (Frames is null || Flash is null)
        {
            return;
        }

        _facesLeft = PlayerPoses.FacesLeft(facingX, _facesLeft, TurnDeadZone);
        Frames.FlipH = _facesLeft;
        if (pose != _pose)
        {
            _pose = pose;
            if (pose == PlayerPose.Attack)
            {
                Frames.Animation = Attack;
            }
            else
            {
                Frames.Play(AnimationFor(pose));
            }
        }

        if (pose == PlayerPose.Attack)
        {
            Frames.Frame = phase switch
            {
                AttackPhase.Windup => 0,
                AttackPhase.Active => 1,
                _ => 2,
            };
        }

        Frames.SpeedScale = pose == PlayerPose.Run ? PlayerPoses.RunSpeedScale(speed, fullSpeed, MinRunSpeedScale) : 1f;
        if (_flashing)
        {
            Mirror();
        }
    }

    /// <inheritdoc/>
    public void SetFlash(Color? color)
    {
        if (Frames is null || Flash is null)
        {
            return;
        }

        _flashing = color is not null;
        if (color is { } c)
        {
            Flash.Modulate = c;
            Mirror();
        }

        Flash.Visible = _flashing;
        Frames.Visible = !_flashing;
    }

    private void Mirror()
    {
        Flash.Animation = Frames.Animation;
        Flash.Frame = Frames.Frame;
        Flash.FlipH = Frames.FlipH;
    }

    private static StringName AnimationFor(PlayerPose pose) => pose switch
    {
        PlayerPose.Run => Run,
        PlayerPose.Dodge => Dodge,
        PlayerPose.Heal => Heal,
        PlayerPose.Down => Down,
        PlayerPose.Attack => Attack,
        _ => Idle,
    };
}
