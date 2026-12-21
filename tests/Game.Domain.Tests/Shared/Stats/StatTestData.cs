using Game.Domain.Shared;
using Game.Domain.Shared.Stats;

namespace Game.Domain.Tests.Shared.Stats;

internal static class StatTestData
{
    public static readonly StatId Power = StatId.Parse("stat.power");
    public static readonly StatId Speed = StatId.Parse("stat.speed");

    public static readonly ContentKey FireOnHit = ContentKey.Parse("run_effect.fire_on_hit");
    public static readonly ContentKey Haste = ContentKey.Parse("status.haste");
    public static readonly ContentKey FireOnHitAsTimed = ContentKey.Parse("status.fire");
    public static readonly ContentKey FireOnHitAsItem = ContentKey.Parse("item.fire");
    public static readonly ContentKey Sword = ContentKey.Parse("item.sword");

    public static StatSheet Sheet(
        float powerBase = 100,
        float min = 0,
        float max = 100_000,
        Action<StatValueChange>? onValueChanged = null,
        PercentRange? percentRange = null) =>
        new(
            [
                new StatDefinition(Power, powerBase, min, max),
                new StatDefinition(Speed, 10, 0, 1_000),
                new StatDefinition(CoreStats.MaxHealth, 50, 1, 9_999),
            ],
            percentRange: percentRange,
            onValueChanged: onValueChanged);

    public static Modifier Flat(float value, StatId? stat = null) => new(stat ?? Power, ModifierOp.Flat, value);

    public static Modifier PercentAdd(float value, StatId? stat = null) => new(stat ?? Power, ModifierOp.PercentAdd, value);

    public static Modifier PercentMult(float value, StatId? stat = null) => new(stat ?? Power, ModifierOp.PercentMult, value);
}
