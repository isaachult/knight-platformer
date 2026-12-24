namespace Game.App;

/// <summary>
/// Input action names, as written in <c>[input]</c> in <c>project.godot</c>. The one place these strings
/// are written; code never spells an action inline. A repo-rule test keeps this list equal to the file.
/// </summary>
public static class InputActions
{
    public const string MoveLeft = "move_left";
    public const string MoveRight = "move_right";
    public const string MoveUp = "move_up";
    public const string MoveDown = "move_down";
    public const string AimLeft = "aim_left";
    public const string AimRight = "aim_right";
    public const string AimUp = "aim_up";
    public const string AimDown = "aim_down";
    public const string Attack = "attack";
    public const string HeavyAttack = "heavy_attack";
    public const string Dodge = "dodge";
    public const string Interact = "interact";
    public const string Pause = "pause";
    public const string Skill1 = "skill_1";
    public const string Skill2 = "skill_2";
    public const string Lure = "lure";
    public const string UseHealCharge = "use_heal_charge";
    public const string Map = "map";
    public const string DevRestart = "dev_restart";
    public const string DevRespawn = "dev_respawn";
    public const string DevCameraPreset = "dev_camera_preset";
}
