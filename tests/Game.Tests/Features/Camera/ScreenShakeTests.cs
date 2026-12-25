using Game.Features.Camera;
using Godot;

namespace Game.Tests.Features.Camera;

public class ScreenShakeTests
{
    private const float MaxOffset = 0.4f;
    private const float Decay = 1.5f;
    private const float Frequency = 15f;
    private const float Dt = 1f / 60f;

    [Fact]
    public void Without_trauma_there_is_no_shake()
    {
        var shake = new ScreenShake();

        Assert.Equal(Vector2.Zero, shake.Update(Dt, Decay, MaxOffset, Frequency));
    }

    [Fact]
    public void Trauma_adds_up_to_one_and_ignores_bad_amounts()
    {
        var shake = new ScreenShake();
        shake.Add(0.6f);
        shake.Add(0.6f);
        shake.Add(-1f);
        shake.Add(float.NaN);

        Assert.Equal(1f, shake.Trauma);
    }

    [Fact]
    public void Trauma_decays_at_the_set_rate_and_stops_at_zero()
    {
        var shake = new ScreenShake();
        shake.Add(1f);

        _ = shake.Update(0.2f, Decay, MaxOffset, Frequency);
        Assert.Equal(1f - (Decay * 0.2f), shake.Trauma, 1e-5f);

        _ = shake.Update(1f, Decay, MaxOffset, Frequency);
        Assert.Equal(0f, shake.Trauma);
        Assert.Equal(Vector2.Zero, shake.Update(Dt, Decay, MaxOffset, Frequency));
    }

    [Fact]
    public void The_offset_stays_within_the_size_for_the_trauma()
    {
        var full = new ScreenShake();
        var half = new ScreenShake();
        full.Add(1f);
        half.Add(0.5f);
        var fullPeak = 0f;
        var halfPeak = 0f;
        for (var i = 0; i < 120; i++)
        {
            var a = full.Update(Dt, 0f, MaxOffset, Frequency);
            var b = half.Update(Dt, 0f, MaxOffset, Frequency);
            Assert.InRange(Mathf.Abs(a.X), 0f, MaxOffset);
            Assert.InRange(Mathf.Abs(a.Y), 0f, MaxOffset);
            Assert.InRange(Mathf.Abs(b.X), 0f, MaxOffset / 4f);
            Assert.InRange(Mathf.Abs(b.Y), 0f, MaxOffset / 4f);
            fullPeak = Mathf.Max(fullPeak, Mathf.Abs(a.X));
            halfPeak = Mathf.Max(halfPeak, Mathf.Abs(b.X));
        }

        // Size grows with trauma squared: half the trauma gives a quarter of the shake.
        Assert.True(fullPeak > MaxOffset * 0.5f);
        Assert.Equal(fullPeak / 4f, halfPeak, 1e-4f);
    }

    [Fact]
    public void The_shake_is_repeatable()
    {
        var a = new ScreenShake();
        var b = new ScreenShake();
        a.Add(0.8f);
        b.Add(0.8f);

        for (var i = 0; i < 30; i++)
        {
            Assert.Equal(a.Update(Dt, Decay, MaxOffset, Frequency), b.Update(Dt, Decay, MaxOffset, Frequency));
        }
    }

    [Fact]
    public void A_new_shake_after_one_has_ended_starts_the_same_way()
    {
        var used = new ScreenShake();
        used.Add(1f);
        for (var i = 0; i < 200; i++)
        {
            _ = used.Update(Dt, Decay, MaxOffset, Frequency);
        }

        var fresh = new ScreenShake();
        used.Add(0.5f);
        fresh.Add(0.5f);

        Assert.Equal(fresh.Update(Dt, Decay, MaxOffset, Frequency), used.Update(Dt, Decay, MaxOffset, Frequency));
    }
}
