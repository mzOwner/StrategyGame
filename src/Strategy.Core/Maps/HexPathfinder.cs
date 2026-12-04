namespace Strategy.Core.Maps;

/// <summary>
/// A* across the six neighbors of each hex.
/// Entering a hex costs that tile's movement cost, or <c>entryCost</c> when a caller supplies one.
/// The starting hex is free.
/// Impassable hexes are never entered. A step that costs more than the remaining movement is not entered.
/// Equal-cost paths keep the one discovered first,
/// and neighbors are explored in <see cref="HexDirection"/> order.
/// The heuristic is hex distance times the cheapest passable step, or zero when a passable step costs nothing.
/// </summary>
public static class HexPathfinder
{
    /// <summary>
    /// Finds a path from <paramref name="start"/> to <paramref name="goal"/> whose entering cost is within
    /// <paramref name="movementPoints"/>. A blocked hex cannot be entered. The goal counts as blocked when
    /// <paramref name="isBlocked"/> says so, so a path never steps on another unit.
    /// </summary>
    public static bool TryFindPath(
        HexMap map,
        HexCoord start,
        HexCoord goal,
        int movementPoints,
        Func<HexCoord, bool> isBlocked,
        out IReadOnlyList<HexCoord> path,
        Func<HexCoord, HexCoord, bool>? rejectsStep = null,
        Func<HexCoord, int>? entryCost = null)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(isBlocked);
        path = [];
        if (movementPoints < 0 || !map.Contains(start) || !map.Contains(goal))
        {
            return false;
        }

        if (start == goal)
        {
            path = [start];
            return true;
        }

        if (!CanEnter(map.GetTile(goal)) || isBlocked(goal))
        {
            return false;
        }

        int step = CheapestStep(map);
        var bestCost = new Dictionary<HexCoord, int> { [start] = 0 };
        var cameFrom = new Dictionary<HexCoord, HexCoord>();
        var queue = new PriorityQueue<HexCoord, (int F, int G, int Order)>();
        int order = 0;
        queue.Enqueue(start, (Estimate(start, goal, step), 0, order++));

        while (queue.Count > 0)
        {
            queue.TryDequeue(out HexCoord current, out (int F, int G, int Order) priority);
            if (!bestCost.TryGetValue(current, out int known) || known != priority.G)
            {
                continue;
            }

            if (current == goal)
            {
                path = Reconstruct(start, goal, cameFrom);
                return true;
            }

            foreach (HexCoord neighbor in map.Neighbors(current))
            {
                HexTile tile = map.GetTile(neighbor);
                if (!CanEnter(tile) || isBlocked(neighbor) || (rejectsStep?.Invoke(current, neighbor) ?? false))
                {
                    continue;
                }

                if (!TryAddCost(priority.G, StepCost(tile, entryCost), movementPoints, out int nextCost))
                {
                    continue;
                }

                if (bestCost.TryGetValue(neighbor, out int previous) && nextCost >= previous)
                {
                    continue;
                }

                bestCost[neighbor] = nextCost;
                cameFrom[neighbor] = current;
                queue.Enqueue(neighbor, (nextCost + Estimate(neighbor, goal, step), nextCost, order++));
            }
        }

        return false;
    }

    /// <summary>
    /// Hexes that can be entered from <paramref name="start"/> without spending more than
    /// <paramref name="movementPoints"/>. The start hex is not included.
    /// Impassable hexes and hexes rejected by <paramref name="isBlocked"/> are omitted.
    /// Results are ordered by row, then column.
    /// A hex accepted by <paramref name="isTerminal"/> can be entered, and the search does not continue past it.
    /// </summary>
    public static IReadOnlyList<HexCoord> FindReachable(
        HexMap map,
        HexCoord start,
        int movementPoints,
        Func<HexCoord, bool> isBlocked,
        Func<HexCoord, HexCoord, bool>? rejectsStep = null,
        Func<HexCoord, int>? entryCost = null,
        Func<HexCoord, bool>? isTerminal = null)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(isBlocked);
        if (movementPoints < 0 || !map.Contains(start))
        {
            return [];
        }

        var bestCost = new Dictionary<HexCoord, int> { [start] = 0 };
        var queue = new PriorityQueue<HexCoord, (int Cost, int Order)>();
        int order = 0;
        queue.Enqueue(start, (0, order++));

        while (queue.Count > 0)
        {
            queue.TryDequeue(out HexCoord current, out (int Cost, int Order) priority);
            if (!bestCost.TryGetValue(current, out int known) || known != priority.Cost)
            {
                continue;
            }

            foreach (HexCoord neighbor in map.Neighbors(current))
            {
                HexTile tile = map.GetTile(neighbor);
                if (!CanEnter(tile) || isBlocked(neighbor) || (rejectsStep?.Invoke(current, neighbor) ?? false))
                {
                    continue;
                }

                if (!TryAddCost(priority.Cost, StepCost(tile, entryCost), movementPoints, out int nextCost))
                {
                    continue;
                }

                if (bestCost.TryGetValue(neighbor, out int previous) && nextCost >= previous)
                {
                    continue;
                }

                bestCost[neighbor] = nextCost;
                if (isTerminal?.Invoke(neighbor) == true)
                {
                    continue;
                }

                queue.Enqueue(neighbor, (nextCost, order++));
            }
        }

        var reachable = new List<HexCoord>(bestCost.Count);
        foreach ((HexCoord hex, int cost) in bestCost)
        {
            if (cost > 0)
            {
                reachable.Add(hex);
            }
        }

        reachable.Sort(static (left, right) =>
        {
            int row = left.R.CompareTo(right.R);
            return row != 0 ? row : left.Q.CompareTo(right.Q);
        });
        return reachable;
    }

    private static int CheapestStep(HexMap map)
    {
        int minimum = int.MaxValue;
        foreach (HexTile tile in map.Tiles)
        {
            if (!CanEnter(tile))
            {
                continue;
            }

            if (tile.MovementCost == 0)
            {
                return 0;
            }

            if (tile.MovementCost < minimum)
            {
                minimum = tile.MovementCost;
            }
        }

        return minimum == int.MaxValue ? 1 : minimum;
    }

    private static int StepCost(HexTile tile, Func<HexCoord, int>? entryCost)
    {
        if (entryCost is null)
        {
            return tile.MovementCost;
        }

        int cost = entryCost(tile.Position);
        if (cost < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(entryCost), cost, "Entry cost cannot be negative.");
        }

        return cost;
    }

    private static bool CanEnter(HexTile tile)
    {
        return tile.Passable;
    }

    private static int Estimate(HexCoord hex, HexCoord goal, int step)
    {
        if (step == 0)
        {
            return 0;
        }

        long product = (long)hex.DistanceTo(goal) * step;
        return product >= int.MaxValue ? int.MaxValue : (int)product;
    }

    private static bool TryAddCost(int current, int step, int movementPoints, out int nextCost)
    {
        long sum = (long)current + step;
        if (sum > movementPoints || sum > int.MaxValue)
        {
            nextCost = 0;
            return false;
        }

        nextCost = (int)sum;
        return true;
    }

    private static IReadOnlyList<HexCoord> Reconstruct(
        HexCoord start,
        HexCoord goal,
        Dictionary<HexCoord, HexCoord> cameFrom)
    {
        var reversed = new List<HexCoord> { goal };
        HexCoord cursor = goal;
        int guard = cameFrom.Count + 1;
        while (cursor != start)
        {
            if (--guard < 0 || !cameFrom.TryGetValue(cursor, out HexCoord previous))
            {
                throw new InvalidOperationException("The path could not be reconstructed.");
            }

            cursor = previous;
            reversed.Add(cursor);
        }

        reversed.Reverse();
        return reversed;
    }
}
