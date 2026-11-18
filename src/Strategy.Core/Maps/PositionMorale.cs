namespace Strategy.Core.Maps;

/// <summary>
/// What one adjacent hex contributes to position morale.
/// A mountain is not an enemy. It does not form a lane.
/// </summary>
public readonly record struct AdjacentHex(bool HoldsEnemy, bool IsMountain)
{
    /// <summary>True when this hex is a mountain or holds an enemy. Either one closes the surround.</summary>
    public bool ClosesSurround => HoldsEnemy || IsMountain;
}

/// <summary>
/// Morale steps from enemy positions around a unit.
/// One step down when enemies occupy both adjacent ends of a lane. Further lanes do not add another step.
/// Two steps down when every adjacent hex is a mountain or holds an enemy. That replaces the lane step.
/// A lane is one hex axis: east-west, northeast-southwest, or northwest-southeast.
/// These steps are morale. They are not debuffs, and resist does not ignore them.
/// </summary>
public static class PositionMorale
{
    /// <summary>Morale lost when at least one lane has an enemy on both adjacent ends. Extra lanes do not add to it.</summary>
    public const int LanePenalty = -1;

    /// <summary>Morale lost when all six adjacent hexes are mountains or hold enemies.</summary>
    public const int SurroundedPenalty = -2;

    /// <summary>
    /// Steps for <paramref name="position"/>.
    /// <paramref name="adjacent"/> describes each of the six neighboring hexes. An off-map hex is open.
    /// </summary>
    public static int Steps(HexCoord position, Func<HexCoord, AdjacentHex> adjacent)
    {
        ArgumentNullException.ThrowIfNull(adjacent);
        Span<bool> enemy = stackalloc bool[6];
        int closed = 0;
        for (int direction = 0; direction < 6; direction++)
        {
            AdjacentHex hex = adjacent(position.Neighbor((HexDirection)direction));
            enemy[direction] = hex.HoldsEnemy;
            if (hex.ClosesSurround)
            {
                closed++;
            }
        }

        if (closed == 6)
        {
            return SurroundedPenalty;
        }

        for (int direction = 0; direction < 3; direction++)
        {
            if (enemy[direction] && enemy[direction + 3])
            {
                return LanePenalty;
            }
        }

        return 0;
    }
}
