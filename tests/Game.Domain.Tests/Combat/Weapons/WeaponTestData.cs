using Game.Domain.Content;

namespace Game.Domain.Tests.Combat.Weapons;

internal static class WeaponTestData
{
    // Timings in multiples of 1/8 s so float sums are exact.
    public static AttackDefinition Step(float damage = 10, float stamina = 0) =>
        new(damage, 1, stamina, WindupSeconds: 0.125f, ActiveSeconds: 0.125f, RecoverySeconds: 0.25f, Reach: 1.5f, Width: 1);

    public static AttackDefinition HeavyAttack(float stamina = 30) =>
        new(30, 5, stamina, WindupSeconds: 0.5f, ActiveSeconds: 0.125f, RecoverySeconds: 0.5f, Reach: 2, Width: 1);

    public static WeaponDefinition Weapon(int steps = 3, float comboWindow = 0.25f, float heavyStamina = 30)
    {
        var list = new List<AttackDefinition?>();
        for (var i = 0; i < steps; i++)
        {
            list.Add(Step(damage: 10 + i));
        }

        return WeaponDefinition.TryCreate("weapon.sample", list, HeavyAttack(heavyStamina), comboWindow, 0.25f, out var weapon, out var problems)
            ? weapon
            : throw new InvalidOperationException(string.Join(" ", problems));
    }
}
