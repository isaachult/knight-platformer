using System;
using Game.Features.Input;
using Game.Features.Player;
using Godot;

namespace Game.Tests.Features.Player;

/// <summary>The player's per-frame math must not allocate (decision 0011).</summary>
public class PlayerAllocationTests
{
    private const int Warmup = 3;
    private const int Iterations = 1000;

    [Fact]
    public void Movement_and_facing_steps_allocate_nothing()
    {
        var velocity = Vector2.Zero;
        var facing = PlayerFacing.Initial;
        Action step = () =>
        {
            velocity = PlayerMotion.Step(velocity, new Vector2(1f, 1f), 5f, 40f, 60f, 1f / 60f);
            facing = PlayerFacing.Resolve(InputDevice.KeyboardMouse, true, new Vector2(4f, 2f), velocity, Vector2.Zero, Vector2.Zero, facing);
            facing = PlayerFacing.Resolve(InputDevice.Controller, false, Vector2.Zero, velocity, new Vector2(0.3f, 0.4f), Vector2.Zero, facing);
            _ = PlayerFacing.YawFor(facing);
        };

        for (var i = 0; i < Warmup; i++)
        {
            step();
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < Iterations; i++)
        {
            step();
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }
}
