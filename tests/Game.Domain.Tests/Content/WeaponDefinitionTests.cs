using Game.Domain.Content;
using static Game.Domain.Tests.Combat.Weapons.WeaponTestData;

namespace Game.Domain.Tests.Content;

public class WeaponDefinitionTests
{
    [Fact]
    public void A_valid_weapon_keeps_its_steps_in_order()
    {
        var weapon = Weapon(steps: 3);

        Assert.Equal(3, weapon.ComboSteps.Count);
        Assert.Equal([10f, 11f, 12f], weapon.ComboSteps.Select(s => s.Damage));
        Assert.Equal("weapon.sample", weapon.Id.ToString());
        Assert.Equal(0.5f, weapon.ComboSteps[0].TotalSeconds);
    }

    [Fact]
    public void A_weapon_needs_a_weapon_id_a_step_and_a_heavy_attack()
    {
        Assert.False(WeaponDefinition.TryCreate("sword", [], null, 0.25f, 0.5f, out var weapon, out var problems));

        Assert.Null(weapon);
        Assert.Contains(problems, p => p.Contains("weapon ID", StringComparison.Ordinal));
        Assert.Contains("A weapon needs at least one combo step.", problems);
        Assert.Contains("A weapon needs a heavy attack.", problems);
    }

    [Fact]
    public void Empty_slots_and_bad_attack_values_are_reported_by_position()
    {
        var bad = Step() with { ActiveSeconds = 0, Reach = float.NaN, Damage = -1 };

        Assert.False(WeaponDefinition.TryCreate("weapon.bad", [Step(), null, bad], HeavyAttack(), 0.25f, 0.5f, out _, out var problems));

        Assert.Contains("Combo step 2 is empty.", problems);
        Assert.Contains(problems, p => p.StartsWith("Combo step 3: the active time", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.StartsWith("Combo step 3: the reach", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.StartsWith("Combo step 3: the damage", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(-0.1f, 0.5f)]
    [InlineData(0.25f, 1.5f)]
    [InlineData(0.25f, -0.1f)]
    [InlineData(float.NaN, 0.5f)]
    public void The_combo_window_and_move_factor_must_be_in_range(float window, float moveFactor)
    {
        Assert.False(WeaponDefinition.TryCreate("weapon.bad", [Step()], HeavyAttack(), window, moveFactor, out _, out var problems));
        Assert.Single(problems);
    }
}
