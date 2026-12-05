namespace McKeyLib.Traverse;

/// <summary>
/// A* search: Dijkstra guided by an admissible heuristic.
/// </summary>
public static class AStar
{
    /// <summary>
    /// A* from <paramref name="start"/> until <paramref name="isGoal"/>.
    /// <paramref name="heuristic"/> must never overestimate remaining cost to the goal region.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">When an edge cost is negative.</exception>
    public static PathResult<T> Search<T>(
        T start,
        NeighborsWithCost<T> neighbors,
        Func<T, long> heuristic,
        Func<T, bool> isGoal)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(neighbors);
        ArgumentNullException.ThrowIfNull(heuristic);
        ArgumentNullException.ThrowIfNull(isGoal);

        var dist = new Dictionary<T, long> { [start] = 0 };
        var prev = new Dictionary<T, T>();
        // Queue item carries g; priority = f = g + h. Stale entries skipped when g ≠ dist[u].
        var pq = new PriorityQueue<(T Node, long G), long>();
        pq.Enqueue((start, 0), heuristic(start));

        while (pq.TryDequeue(out var item, out _))
        {
            var (u, gu) = item;
            if (!dist.TryGetValue(u, out var best) || gu != best)
                continue;

            if (isGoal(u))
                return PathResult<T>.Hit(u, dist, prev);

            foreach (var (v, w) in neighbors(u))
            {
                if (w < 0)
                    throw new ArgumentOutOfRangeException(
                        nameof(neighbors),
                        w,
                        "A* requires non-negative edge weights.");

                long ng;
                try
                {
                    ng = checked(gu + w);
                }
                catch (OverflowException)
                {
                    continue;
                }

                if (dist.TryGetValue(v, out var old) && ng >= old)
                    continue;

                dist[v] = ng;
                prev[v] = u;
                long f;
                try
                {
                    f = checked(ng + heuristic(v));
                }
                catch (OverflowException)
                {
                    f = long.MaxValue;
                }

                pq.Enqueue((v, ng), f);
            }
        }

        return PathResult<T>.Miss(dist, prev);
    }

    /// <summary>A* that stops at <paramref name="target"/>.</summary>
    public static PathResult<T> Search<T>(
        T start,
        NeighborsWithCost<T> neighbors,
        Func<T, long> heuristic,
        T target)
        where T : notnull
    {
        var cmp = EqualityComparer<T>.Default;
        return Search(start, neighbors, heuristic, n => cmp.Equals(n, target));
    }
}
