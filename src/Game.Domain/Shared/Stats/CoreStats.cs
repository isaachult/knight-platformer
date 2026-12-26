namespace Game.Domain.Shared.Stats;

/// <summary>
/// Stats the code reads directly. All other stats exist only as content. Every stat listed here must
/// have a file in <c>game/content/stats/</c>; loading fails without it. (Named <c>CoreStats</c>,
/// not <c>Stats</c>, so it doesn't clash with the <c>Game.Domain.Shared.Stats</c> namespace.)
/// </summary>
public static class CoreStats
{
    /// <summary>Maximum health. Combatants clamp current HP when it drops and keep it when it rises (decision 0005).</summary>
    public static readonly StatId MaxHealth = StatId.Parse("stat.max_health");

    /// <summary>Maximum stamina. Like max health: a drop clamps current stamina, a rise keeps it.</summary>
    public static readonly StatId MaxStamina = StatId.Parse("stat.max_stamina");

    /// <summary>Stamina regained per second once the regen delay has passed.</summary>
    public static readonly StatId StaminaRegen = StatId.Parse("stat.stamina_regen");

    /// <summary>Seconds after spending stamina before it starts to regenerate.</summary>
    public static readonly StatId StaminaRegenDelay = StatId.Parse("stat.stamina_regen_delay");

    /// <summary>Stamina a dodge costs. A dodge needs at least this much.</summary>
    public static readonly StatId DodgeCost = StatId.Parse("stat.dodge_cost");

    /// <summary>Metres a dodge travels. Read by presentation, which moves the body.</summary>
    public static readonly StatId DodgeDistance = StatId.Parse("stat.dodge_distance");

    /// <summary>Seconds a dodge lasts (the combatant counts as dodging).</summary>
    public static readonly StatId DodgeDuration = StatId.Parse("stat.dodge_duration");

    /// <summary>Seconds of invulnerability from the start of a dodge.</summary>
    public static readonly StatId DodgeInvulnerability = StatId.Parse("stat.dodge_invulnerability");

    /// <summary>
    /// Seconds of invulnerability after taking damage (the hit window). The default is short, for enemies
    /// (weapons stop one swing landing twice themselves); the player's content sets a longer one.
    /// </summary>
    public static readonly StatId HitInvulnerability = StatId.Parse("stat.hit_invulnerability");

    /// <summary>Fraction of incoming knockback ignored: 0 takes all of it, 1 none.</summary>
    public static readonly StatId KnockbackResistance = StatId.Parse("stat.knockback_resistance");

    /// <summary>Top movement speed on the ground, in metres per second. Read by presentation, which moves the body.</summary>
    public static readonly StatId MoveSpeed = StatId.Parse("stat.move_speed");

    /// <summary>How fast movement speeds up toward the input's direction and speed, in metres per second squared.</summary>
    public static readonly StatId MoveAcceleration = StatId.Parse("stat.move_acceleration");

    /// <summary>How fast movement slows to a stop with no input, in metres per second squared.</summary>
    public static readonly StatId MoveDeceleration = StatId.Parse("stat.move_deceleration");

    /// <summary>Health one heal charge restores (when its use finishes).</summary>
    public static readonly StatId HealChargeAmount = StatId.Parse("stat.heal_charge_amount");

    /// <summary>Seconds it takes to use a heal charge; losing health or dodging in that time interrupts it.</summary>
    public static readonly StatId HealChargeSeconds = StatId.Parse("stat.heal_charge_seconds");

    /// <summary>The share of movement speed left while using a heal charge (0 stands still, 1 full speed).</summary>
    public static readonly StatId HealMoveFactor = StatId.Parse("stat.heal_move_factor");

    /// <summary>Multiplies every skill's cooldown when it is used (1 = as written, 0.8 = 20 % shorter).</summary>
    public static readonly StatId SkillCooldownFactor = StatId.Parse("stat.skill_cooldown_factor");
    /// <summary>How far from its holder the lure's point can be, in metres.</summary>
    public static readonly StatId LureRange = StatId.Parse("stat.lure_range");

    /// <summary>How close to the lure's point (metres) an enemy with the lure's tag must be to chase it.</summary>
    public static readonly StatId LureChaseRadius = StatId.Parse("stat.lure_chase_radius");

    /// <summary>Seconds the lure shines on a full battery.</summary>
    public static readonly StatId LureBatterySeconds = StatId.Parse("stat.lure_battery_seconds");

    /// <summary>Seconds after the lure stops shining before its battery refills.</summary>
    public static readonly StatId LureRefillDelay = StatId.Parse("stat.lure_refill_delay");

    /// <summary>Share of a full lure battery refilled per second.</summary>
    public static readonly StatId LureRefillRate = StatId.Parse("stat.lure_refill_rate");

    /// <summary>After the lure's battery ran empty, the share it must refill to before it shines again.</summary>
    public static readonly StatId LureRestartFraction = StatId.Parse("stat.lure_restart_fraction");

    /// <summary>Seconds an enemy stands confused after the lure stops pulling it.</summary>
    public static readonly StatId LureDistractSeconds = StatId.Parse("stat.lure_distract_seconds");

    /// <summary>
    /// Every stat the code reads. Add new ones here too. Keep this last: static fields initialise in
    /// order, so the fields above must come first or <c>All</c> would hold default IDs.
    /// </summary>
    public static IReadOnlyList<StatId> All { get; } =
    [
        MaxHealth,
        MaxStamina,
        StaminaRegen,
        StaminaRegenDelay,
        DodgeCost,
        DodgeDistance,
        DodgeDuration,
        DodgeInvulnerability,
        HitInvulnerability,
        KnockbackResistance,
        MoveSpeed,
        MoveAcceleration,
        MoveDeceleration,
        HealChargeAmount,
        HealChargeSeconds,
        HealMoveFactor,
        SkillCooldownFactor,
        LureRange,
        LureChaseRadius,
        LureBatterySeconds,
        LureRefillDelay,
        LureRefillRate,
        LureRestartFraction,
        LureDistractSeconds,
    ];
}
