namespace Game.Domain.Shared.Config;

/// <summary>
/// An inclusive range of percent values written as fractions (<c>0.25</c> = +25%, <c>-1</c> = -100%).
/// Float, like the values it is checked against.
/// </summary>
public readonly record struct PercentRange(float Min, float Max)
{
    /// <summary>Whether <paramref name="value"/> lies in [<see cref="Min"/>, <see cref="Max"/>]. NaN never does.</summary>
    public bool Contains(float value) => value >= Min && value <= Max;
}
