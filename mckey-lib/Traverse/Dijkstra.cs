namespace McKeyLib.Traverse;

/// <summary>
/// Dijkstra shortest path with non-negative <see cref="long"/> edge weights.
/// </summary>
public static class Dijkstra
{
    /// <summary>
    /// Single-source Dijkstra. <paramref name="isGoal"/> may early-stop;
    /// pass <c>null</c> to explore all reachable nodes.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">When an edge cost is negative.</exception>
    public static PathResult<T> Search<T>(
        T start,
        NeighborsWithCost<T> neighbors,
        Func<T, long, bool>? isGoal = null)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(neighbors);

        var dist = new Dictionary<T, long> { [start] = 0 };
        var prev = new Dictionary<T, T>();
        var pq = new PriorityQueue<T, long>();
        pq.Enqueue(start, 0);

        while (pq.TryDequeue(out var u, out var du))
        {
            if (!dist.TryGetValue(u, out var best) || du != best)
                continue; // stale

            if (isGoal is not null && isGoal(u, du))
                return PathResult<T>.Hit(u, dist, prev);

            foreach (var (v, w) in neighbors(u))
            {
                if (w < 0)
                    throw new ArgumentOutOfRangeException(
                        nameof(neighbors),
                        w,
                        "Dijkstra requires non-negative edge weights.");

                long nd;
                try
                {
                    nd = checked(du + w);
                }
                catch (OverflowException)
                {
                    continue;
                }

                if (dist.TryGetValue(v, out var old) && nd >= old)
                    continue;

                dist[v] = nd;
                prev[v] = u;
                pq.Enqueue(v, nd);
            }
        }

        return PathResult<T>.Miss(dist, prev);
    }

    /// <summary>Dijkstra that stops at <paramref name="target"/>.</summary>
    public static PathResult<T> Search<T>(T start, NeighborsWithCost<T> neighbors, T target)
        where T : notnull
    {
        var cmp = EqualityComparer<T>.Default;
        return Search(start, neighbors, (n, _) => cmp.Equals(n, target));
    }

    /// <summary>Dijkstra with a node-only goal predicate.</summary>
    public static PathResult<T> Search<T>(
        T start,
        NeighborsWithCost<T> neighbors,
        Func<T, bool> isGoal)
        where T : notnull =>
        Search(start, neighbors, (n, _) => isGoal(n));
}
