using Game.Features.Combat;
using Godot;

namespace Game.Tests.Features.Combat;

public class KnockbackTests
{
    [Fact]
    public void A_push_starts_at_its_strength_along_the_direction()
    {
        var knockback = new Knockback();

        knockback.Add(new Vector2(0, 2), 5f);

        Assert.Equal(new Vector2(0, 5), knockback.Velocity);
    }

    [Fact]
    public void A_push_halves_each_half_life_and_then_stops()
    {
        var knockback = new Knockback();
        knockback.Add(Vector2.Right, 4f);

        knockback.Step(0.1f, 0.1f);
        Assert.Equal(2f, knockback.Velocity.X, 3);

        for (var i = 0; i < 100; i++)
        {
            knockback.Step(0.1f, 0.1f);
        }

        Assert.Equal(Vector2.Zero, knockback.Velocity);
    }

    [Fact]
    public void Zero_strength_zero_direction_or_no_half_life_do_nothing_lasting()
    {
        var knockback = new Knockback();
        knockback.Add(Vector2.Zero, 5f);
        knockback.Add(Vector2.Up, 0f);
        Assert.Equal(Vector2.Zero, knockback.Velocity);

        knockback.Add(Vector2.Up, 3f);
        knockback.Step(0.016f, 0f);
        Assert.Equal(Vector2.Zero, knockback.Velocity);
    }

    [Fact]
    public void Pushes_add_up()
    {
        var knockback = new Knockback();
        knockback.Add(Vector2.Right, 2f);
        knockback.Add(Vector2.Down, 2f);

        Assert.Equal(new Vector2(2, 2), knockback.Velocity);
    }

    [Fact]
    public void A_wall_drops_only_the_part_going_into_it()
    {
        var normal = Vector2.Right;

        Assert.Equal(new Vector2(0, 3), Knockback.WithoutInto(new Vector2(-2, 3), normal));
        Assert.Equal(new Vector2(2, 3), Knockback.WithoutInto(new Vector2(2, 3), normal));

        var knockback = new Knockback();
        knockback.Add(Vector2.Left, 4f);
        knockback.Block(normal);
        Assert.Equal(Vector2.Zero, knockback.Velocity);
    }
}
