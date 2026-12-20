namespace Game.Domain.Shared.Stats;

/// <summary>How a modifier changes a stat. Percent values are fractions (<c>0.25</c> = +25%).</summary>
public enum ModifierOp
{
    /// <summary>Added to the base before any percentages.</summary>
    Flat = 0,

    /// <summary>Summed with other additive percentages: × max(0, 1 + Σ).</summary>
    PercentAdd = 1,

    /// <summary>Each one multiplies on its own: × max(0, 1 + value).</summary>
    PercentMult = 2,
}
