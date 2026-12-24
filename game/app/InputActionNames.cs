using Godot;

namespace Game.App;

/// <summary>
/// <see cref="InputActions"/> as cached <see cref="StringName"/>s, so per-frame <c>Input</c> calls don't
/// allocate. Not linkable into tests (it uses engine types).
/// </summary>
public static class InputActionNames
{
    public static readonly StringName MoveLeft = InputActions.MoveLeft;
    public static readonly StringName MoveRight = InputActions.MoveRight;
    public static readonly StringName MoveUp = InputActions.MoveUp;
    public static readonly StringName MoveDown = InputActions.MoveDown;
    public static readonly StringName AimLeft = InputActions.AimLeft;
    public static readonly StringName AimRight = InputActions.AimRight;
    public static readonly StringName AimUp = InputActions.AimUp;
    public static readonly StringName AimDown = InputActions.AimDown;
    public static readonly StringName Attack = InputActions.Attack;
    public static readonly StringName HeavyAttack = InputActions.HeavyAttack;
    public static readonly StringName Dodge = InputActions.Dodge;
    public static readonly StringName Interact = InputActions.Interact;
    public static readonly StringName Pause = InputActions.Pause;
    public static readonly StringName Skill1 = InputActions.Skill1;
    public static readonly StringName Skill2 = InputActions.Skill2;
    public static readonly StringName Lure = InputActions.Lure;
    public static readonly StringName UseHealCharge = InputActions.UseHealCharge;
    public static readonly StringName Map = InputActions.Map;
    public static readonly StringName DevRestart = InputActions.DevRestart;
    public static readonly StringName DevRespawn = InputActions.DevRespawn;
    public static readonly StringName DevCameraPreset = InputActions.DevCameraPreset;
}
