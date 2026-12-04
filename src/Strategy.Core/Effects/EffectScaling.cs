namespace Strategy.Core.Effects;

/// <summary>
/// Linear upgrade scaling. Resolved magnitude is base + (magnitude per rank * clamped rank).
/// A max rank of zero ignores rank and returns the base magnitude.
/// </summary>
public readonly record struct EffectScaling(int MagnitudePerRank, int MaxRank)
{
    /// <summary>Scaling that leaves the base magnitude unchanged.</summary>
    public static EffectScaling None { get; } = new(0, 0);

    /// <summary>
    /// Returns the scaled magnitude. Rank below zero is rejected.
    /// Rank above <see cref="MaxRank"/> is clamped when a cap is set.
    /// </summary>
    public int Resolve(int baseMagnitude, int rank)
    {
        if (baseMagnitude < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(baseMagnitude), baseMagnitude, "Base magnitude cannot be negative.");
        }

        if (rank < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(rank), rank, "Upgrade rank cannot be negative.");
        }

        if (MagnitudePerRank < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(MagnitudePerRank), MagnitudePerRank, "Magnitude per rank cannot be negative.");
        }

        if (MaxRank < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(MaxRank), MaxRank, "Max rank cannot be negative.");
        }

        int clampedRank = MaxRank > 0 ? Math.Min(rank, MaxRank) : 0;
        long scaled = (long)baseMagnitude + ((long)MagnitudePerRank * clampedRank);
        return scaled >= int.MaxValue ? int.MaxValue : (int)scaled;
    }
}
