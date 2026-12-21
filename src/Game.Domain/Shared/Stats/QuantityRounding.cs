namespace Game.Domain.Shared.Stats;

/// <summary>Turns float stat results into integer quantities (damage dealt, counts).</summary>
/// <remarks>
/// Fractional count bonuses (2.4 materials) round probabilistically instead, drawing from their own
/// <c>reward_rounding</c> stream; that belongs to rewards (decisions 0005 and 0008), not here.
/// </remarks>
public static class QuantityRounding
{
    /// <summary>Rounds to the nearest integer, halves away from zero (2.5 → 3, −2.5 → −3).
    /// Throws <see cref="ArgumentOutOfRangeException"/> for NaN or infinity and <see cref="OverflowException"/> if the
    /// result doesn't fit an <see cref="int"/>.</summary>
    public static int RoundToInt(float value)
    {
        if (!float.IsFinite(value))
        {
            throw new ArgumentOutOfRangeException(nameof(value), "Value must be finite.");
        }

        return checked((int)MathF.Round(value, MidpointRounding.AwayFromZero));
    }
}
