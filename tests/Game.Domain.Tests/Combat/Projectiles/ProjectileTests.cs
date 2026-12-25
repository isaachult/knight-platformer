using System.Numerics;
using Game.Domain.Combat.Effects;
using Game.Domain.Combat.Projectiles;
using Game.Domain.Content;
using Game.Domain.Shared;
using Game.Domain.Shared.Config;
using Game.Domain.Shared.Stats;

namespace Game.Domain.Tests.Combat.Projectiles;

public class ProjectileTests
{
    internal static ProjectileDefinition Bolt(float speed = 10f, float lifetime = 1f, int maxHits = 1, params EffectDefinition?[] onHit) =>
        ProjectileDefinition.TryCreate("projectile.bolt", speed, lifetime, 0.2f, maxHits, true, onHit.Length == 0 ? [new DealDamageEffect(5)] : onHit, out var bolt, out var problems)
            ? bolt
            : throw new InvalidOperationException(string.Join(" ", problems));

    [Fact]
    public void A_valid_projectile_keeps_its_numbers_and_effects()
    {
        var bolt = Bolt(maxHits: 3);

        Assert.Equal("projectile.bolt", bolt.Key.ToString());
        Assert.Equal(10f, bolt.Speed);
        Assert.Equal(3, bolt.MaxHits);
        Assert.True(bolt.StopsAtWalls);
        Assert.IsType<DealDamageEffect>(Assert.Single(bolt.OnHit));
    }

    [Fact]
    public void Every_bad_field_is_reported()
    {
        Assert.False(ProjectileDefinition.TryCreate("enemy.bolt", 0f, float.NaN, -1f, 0, false, [], out var bolt, out var problems));

        Assert.Null(bolt);
        Assert.Contains(problems, p => p.Contains("projectile ID", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.Contains("speed", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.Contains("lifetime", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.Contains("radius", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.Contains("max hits", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.Contains("at least one on-hit effect", StringComparison.Ordinal));
    }

    [Fact]
    public void Bad_effects_are_reported_as_on_hit_lines()
    {
        Assert.False(ProjectileDefinition.TryCreate("projectile.bolt", 1f, 1f, 0.1f, 1, true, [new HealEffect(-1)], out _, out var problems));

        Assert.Contains(problems, p => p.StartsWith("On-hit effect 1:", StringComparison.Ordinal));
    }

    [Fact]
    public void Its_effects_references_and_config_checks_are_passed_on()
    {
        var bolt = Bolt(onHit: [new SpawnEffect(ContentKey.Parse("projectile.split")), new AddModifiersEffect([new Modifier(CoreStats.MoveSpeed, ModifierOp.PercentAdd, -50f)], 1)]);
        var references = new List<ContentKey>();
        var problems = new List<string>();

        bolt.CollectReferences(references);
        bolt.CheckConfig(GameConfig.ForTests, problems);

        Assert.Equal([ContentKey.Parse("projectile.split"), CoreStats.MoveSpeed.Key], references);
        Assert.StartsWith("On-hit effect 2:", Assert.Single(problems), StringComparison.Ordinal);
    }

    [Fact]
    public void It_flies_straight_at_its_speed_with_a_normalised_direction()
    {
        var flight = new ProjectileFlight(Bolt(speed: 10f), new Vector2(1, 1), new Vector2(0, 3));

        flight.Step(0.25f);

        Assert.Equal(Vector2.UnitY, flight.Direction);
        Assert.Equal(new Vector2(1, 3.5f), flight.Position);
        Assert.False(flight.IsDone);
    }

    [Fact]
    public void Its_range_is_exactly_speed_times_lifetime_whatever_the_frame_size()
    {
        var flight = new ProjectileFlight(Bolt(speed: 10f, lifetime: 1f), Vector2.Zero, Vector2.UnitX);

        for (var i = 0; i < 7; i++)
        {
            flight.Step(0.3f);
        }

        Assert.True(flight.IsDone);
        Assert.Equal(10f, flight.Position.X, 4);
        Assert.Equal(1f, flight.Age, 4);
    }

    [Fact]
    public void It_is_done_after_its_last_allowed_hit()
    {
        var flight = new ProjectileFlight(Bolt(maxHits: 2), Vector2.Zero, Vector2.UnitX);

        flight.RecordHit();
        Assert.False(flight.IsDone);
        flight.RecordHit();
        Assert.True(flight.IsDone);
        flight.RecordHit();
        Assert.Equal(2, flight.Hits);
    }

    [Fact]
    public void Stop_ends_it_and_later_steps_do_nothing()
    {
        var flight = new ProjectileFlight(Bolt(), Vector2.Zero, Vector2.UnitX);

        flight.Stop();
        flight.Step(0.5f);

        Assert.True(flight.IsDone);
        Assert.Equal(Vector2.Zero, flight.Position);
    }

    [Fact]
    public void A_direction_without_length_or_a_bad_origin_is_refused()
    {
        Assert.Throws<ArgumentException>(() => new ProjectileFlight(Bolt(), Vector2.Zero, Vector2.Zero));
        Assert.Throws<ArgumentException>(() => new ProjectileFlight(Bolt(), Vector2.Zero, new Vector2(float.NaN, 1)));
        Assert.Throws<ArgumentException>(() => new ProjectileFlight(Bolt(), new Vector2(float.PositiveInfinity, 0), Vector2.UnitX));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ProjectileFlight(Bolt(), Vector2.Zero, Vector2.UnitX).Step(-1f));
    }

    [Fact]
    public void A_projectile_faster_than_its_diameter_per_frame_is_refused()
    {
        Assert.False(ProjectileDefinition.TryCreate("projectile.bolt", 30f, 1f, 0.2f, 1, true, [new DealDamageEffect(1)], out _, out var problems));
        Assert.Contains(problems, p => p.Contains("diameter", StringComparison.Ordinal));

        Assert.True(ProjectileDefinition.TryCreate("projectile.bolt", 24f, 1f, 0.2f, 1, true, [new DealDamageEffect(1)], out _, out _));
    }
}
