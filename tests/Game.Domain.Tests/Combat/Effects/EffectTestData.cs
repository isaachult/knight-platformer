using System.Numerics;
using Game.Domain.Combat.Contracts;
using Game.Domain.Combat.Effects;
using Game.Domain.Shared;
using static Game.Domain.Tests.Combat.CombatTestData;

namespace Game.Domain.Tests.Combat.Effects;

internal static class EffectTestData
{
    public static readonly ContentKey Skill = ContentKey.Parse("skill.test_strike");
    public static readonly ContentKey Bolt = ContentKey.Parse("projectile.test_bolt");

    public static EffectList List(params EffectDefinition[] effects)
    {
        Assert.True(EffectList.TryCreate(effects, "test", out var list, out var problems), string.Join('\n', problems));
        return list;
    }

    /// <summary>The player uses effects on the enemy, at (1, 2), facing +x.</summary>
    public static EffectContext PlayerOnEnemy => new(PlayerId, Team.Player, Skill, EnemyId, new Vector2(1, 2), Vector2.UnitX);
}
