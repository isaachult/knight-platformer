using System;
using Game.Features.Camera;
using Godot;

namespace Game.Tests.Features.Camera;

/// <summary>The camera's per-frame math must not allocate (decision 0011).</summary>
public class CameraAllocationTests
{
    [Fact]
    public void Follow_and_shake_allocate_nothing()
    {
        var shake = new ScreenShake();
        var focus = Vector3.Zero;
        var lead = Vector2.Zero;
        Action step = () =>
        {
            shake.Add(0.01f);
            lead = CameraRigMath.Follow(lead, new Vector2(1.5f, 0f), 0.25f, 1f / 60f);
            focus = CameraRigMath.Follow(focus, new Vector3(lead.X, 0f, lead.Y), 0.1f, 1f / 60f);
            _ = shake.Update(1f / 60f, 1.5f, 0.4f, 15f);
        };

        for (var i = 0; i < 3; i++)
        {
            step();
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1000; i++)
        {
            step();
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }
}
