using Game.Domain.Combat;
using Game.Domain.Combat.Contracts;
using Game.Domain.Shared.Config;
using Game.Domain.Shared.Events;
using Game.Domain.Shared.Stats;
using Game.Domain.Tests.Fakes;

namespace Game.Domain.Tests.Combat;

/// <summary>
/// Test numbers for combat stats. They needn't match the shipped stat files: tuning is content-only.
/// </summary>
internal static class CombatTestData
{
    public const float MaxHealth = 100;
    public const float MaxStamina = 100;
    public const float StaminaRegen = 50;
    public const float StaminaRegenDelay = 0.5f;
    public const float DodgeCost = 30;
    public const float DodgeDuration = 0.4f;
    public const float DodgeInvulnerability = 0.2f;
    public const float HitInvulnerability = 0.5f;
    public const float HealChargeAmount = 40f;
    public const float HealChargeSeconds = 1f;
    public const float LureRange = 10f;
    public const float LureChaseRadius = 6f;
    public const float LureBatterySeconds = 4f;
    public const float LureRefillDelay = 1f;
    public const float LureRefillRate = 0.5f;
    public const float LureRestartFraction = 0.25f;
    public const float LureDistractSeconds = 0.5f;

    public static readonly CombatantId PlayerId = new(1);
    public static readonly CombatantId EnemyId = new(2);
    public static readonly CombatantId SecondEnemyId = new(3);

    public static StatDefinition[] Definitions(float knockbackResistance = 0) =>
    [
        new(CoreStats.MaxHealth, MaxHealth, 1, 9_999),
        new(CoreStats.MaxStamina, MaxStamina, 1, 9_999),
        new(CoreStats.StaminaRegen, StaminaRegen, 0, 1_000),
        new(CoreStats.StaminaRegenDelay, StaminaRegenDelay, 0, 10),
        new(CoreStats.DodgeCost, DodgeCost, 0, 1_000),
        new(CoreStats.DodgeDistance, 3, 0, 50),
        new(CoreStats.DodgeDuration, DodgeDuration, 0.05f, 5),
        new(CoreStats.DodgeInvulnerability, DodgeInvulnerability, 0, 5),
        new(CoreStats.HitInvulnerability, HitInvulnerability, 0, 10),
        new(CoreStats.KnockbackResistance, knockbackResistance, 0, 1),
        new(CoreStats.HealChargeAmount, HealChargeAmount, 0, 9_999),
        new(CoreStats.HealChargeSeconds, HealChargeSeconds, 0.05f, 10),
        new(CoreStats.HealMoveFactor, 0.4f, 0, 1),
        new(CoreStats.SkillCooldownFactor, 1, 0.1f, 10),
        new(CoreStats.LureRange, LureRange, 0.5f, 50),
        new(CoreStats.LureChaseRadius, LureChaseRadius, 0.1f, 30),
        new(CoreStats.LureBatterySeconds, LureBatterySeconds, 0.1f, 60),
        new(CoreStats.LureRefillDelay, LureRefillDelay, 0, 10),
        new(CoreStats.LureRefillRate, LureRefillRate, 0.01f, 10),
        new(CoreStats.LureRestartFraction, LureRestartFraction, 0.01f, 1),
        new(CoreStats.LureDistractSeconds, LureDistractSeconds, 0, 10),
    ];

    public static Combatant Player(IReadOnlyDictionary<StatId, float>? baseValues = null) =>
        new(PlayerId, Team.Player, Definitions(), baseValues);

    public static Combatant Enemy(CombatantId? id = null, IReadOnlyDictionary<StatId, float>? baseValues = null, float knockbackResistance = 0) =>
        new(id ?? EnemyId, Team.Enemy, Definitions(knockbackResistance), baseValues);
}

/// <summary>An encounter on a real bus, with every combat event it publishes captured in order.</summary>
internal sealed class EncounterFixture : IDisposable
{
    private readonly List<IDisposable> _subscriptions = [];

    public EncounterFixture(bool friendlyFire = false)
    {
        Bus = new EventBus(new EventBusOptions { IsDebug = true }, new RecordingGameLog());
        Encounter = new Encounter(GameConfig.ForTests with { FriendlyFire = friendlyFire }, Bus);
        _subscriptions.Add(Bus.Subscribe<DamageDealt>(Published.Add));
        _subscriptions.Add(Bus.Subscribe<EnemyKilled>(Published.Add));
        _subscriptions.Add(Bus.Subscribe<PlayerDied>(Published.Add));
        _subscriptions.Add(Bus.Subscribe<DodgeStarted>(Published.Add));
    }

    public EventBus Bus { get; }

    public Encounter Encounter { get; }

    public List<IDomainEvent> Published { get; } = [];

    public static EncounterFixture WithPlayerAndEnemy(out Combatant player, out Combatant enemy, bool friendlyFire = false)
    {
        var fixture = new EncounterFixture(friendlyFire);
        player = CombatTestData.Player();
        enemy = CombatTestData.Enemy();
        fixture.Encounter.Add(player);
        fixture.Encounter.Add(enemy);
        return fixture;
    }

    public void Dispose()
    {
        foreach (var subscription in _subscriptions)
        {
            subscription.Dispose();
        }
    }
}
