namespace Game.Domain.Content;

/// <summary>What a skill's effects aim at.</summary>
public enum SkillTargeting
{
    /// <summary>The user: effects on the target land on the one using it (a buff, a heal).</summary>
    Self = 0,

    /// <summary>The user's aim: no target; effects start at the user and go the aim's way (a projectile).</summary>
    Aim = 1,
}
