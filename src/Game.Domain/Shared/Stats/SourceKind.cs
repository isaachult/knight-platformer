namespace Game.Domain.Shared.Stats;

/// <summary>
/// What kind of thing granted a modifier. The numeric value is part of the fixed summation order,
/// so values are explicit and must never be renumbered.
/// </summary>
public enum SourceKind
{
    /// <summary>Unset (<c>default</c>); never valid for a grant.</summary>
    None = 0,

    /// <summary>Character level.</summary>
    Level = 1,

    /// <summary>A skill tree node.</summary>
    SkillTree = 2,

    /// <summary>An achievement reward.</summary>
    Achievement = 3,

    /// <summary>A hub upgrade.</summary>
    Upgrade = 4,

    /// <summary>An item.</summary>
    Item = 5,

    /// <summary>A run effect earned during a run.</summary>
    RunEffect = 6,

    /// <summary>A buff from a consumable (such as a heal charge).</summary>
    Consumable = 7,

    /// <summary>A status effect.</summary>
    Status = 8,

    /// <summary>A modifier added by an effect (<c>AddModifier</c>), usually as a child grant.</summary>
    Effect = 9,

    /// <summary>A grant with a duration; <see cref="StatSheet.Tick"/> removes it when it expires.</summary>
    Timed = 10,
}
