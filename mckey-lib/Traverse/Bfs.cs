namespace McKeyLib.Traverse;

/// <summary>
/// Breadth-first search: unweighted shortest path, flood fill, multi-source distance maps.
/// </summary>
public static class Bfs
{
    /// <summary>
    /// Single-source BFS. <paramref name="isGoal"/> may early-stop;
    /// pass <c>null</c> or always-false for a full flood (<see cref="PathResult{T}.Goal"/> is then null).
    /// </summary>
    public static PathResult<T> Search<T>(
        T start,
        Neighbors<T> neighbors,
        Func<T, long, bool>? isGoal = null)
        where T : notnull =>
        SearchMulti([start], neighbors, isGoal);

    /// <summary>BFS that stops at <paramref name="target"/> (equality via <see cref="EqualityComparer{T}.Default"/>).</summary>
    public static PathResult<T> Search<T>(T start, Neighbors<T> neighbors, T target)
        where T : notnull
    {
        var cmp = EqualityComparer<T>.Default;
        return Search(start, neighbors, (n, _) => cmp.Equals(n, target));
    }

    /// <summary>BFS with a node-only goal predicate.</summary>
    public static PathResult<T> Search<T>(T start, Neighbors<T> neighbors, Func<T, bool> isGoal)
        where T : notnull =>
        Search(start, neighbors, (n, _) => isGoal(n));

    /// <summary>
    /// Multi-source BFS: every start has distance <c>0</c>.
    /// Useful for “distance to nearest X” maps.
    /// </summary>
    public static PathResult<T> SearchMulti<T>(
        IEnumerable<T> starts,
        Neighbors<T> neighbors,
        Func<T, long, bool>? isGoal = null)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(starts);
        ArgumentNullException.ThrowIfNull(neighbors);

        var dist = new Dictionary<T, long>();
        var prev = new Dictionary<T, T>();
        var q = new Queue<T>();

        foreach (var s in starts)
        {
            if (!dist.TryAdd(s, 0))
                continue;
            q.Enqueue(s);
        }

        while (q.Count > 0)
        {
            var u = q.Dequeue();
            var du = dist[u];
            if (isGoal is not null && isGoal(u, du))
                return PathResult<T>.Hit(u, dist, prev);

            foreach (var v in neighbors(u))
            {
                if (!dist.TryAdd(v, du + 1))
                    continue;
                prev[v] = u;
                q.Enqueue(v);
            }
        }

        return PathResult<T>.Miss(dist, prev);
    }

    /// <summary>Reachable set from <paramref name="start"/> (flood fill).</summary>
    public static HashSet<T> Flood<T>(T start, Neighbors<T> neighbors)
        where T : notnull =>
        FloodMulti([start], neighbors);

    /// <summary>Union of reachable sets from every start.</summary>
    public static HashSet<T> FloodMulti<T>(IEnumerable<T> starts, Neighbors<T> neighbors)
        where T : notnull =>
        SearchMulti(starts, neighbors).Dist.Keys.ToHashSet();

    /// <summary>
    /// Number of distinct <b>shortest</b> unweighted paths from <paramref name="start"/> to <paramref name="goal"/>.
    /// O(V+E). Returns <c>0</c> if unreachable.
    /// </summary>
    public static long CountShortestPaths<T>(T start, T goal, Neighbors<T> neighbors)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(neighbors);
        var cmp = EqualityComparer<T>.Default;
        if (cmp.Equals(start, goal))
            return 1L;

        var dist = new Dictionary<T, long>();
        var ways = new Dictionary<T, long>();
        var q = new Queue<T>();
        dist[start] = 0;
        ways[start] = 1;
        q.Enqueue(start);

        while (q.Count > 0)
        {
            var u = q.Dequeue();
            var du = dist[u];
            if (dist.TryGetValue(goal, out var goalD) && du >= goalD)
                continue;

            var wu = ways[u];
            foreach (var v in neighbors(u))
            {
                var cand = du + 1;
                if (!dist.TryGetValue(v, out var dv))
                {
                    dist[v] = cand;
                    ways[v] = wu;
                    q.Enqueue(v);
                }
                else if (dv == cand)
                {
                    ways[v] = checked(ways[v] + wu);
                }
            }
        }

        return ways.GetValueOrDefault(goal, 0L);
    }

    /// <summary>
    /// All <b>shortest</b> unweighted paths from <paramref name="start"/> to <paramref name="goal"/>.
    /// May be exponential — prefer <see cref="CountShortestPaths{T}"/> when only the count is needed.
    /// </summary>
    public static IReadOnlyList<IReadOnlyList<T>> AllShortestPaths<T>(
        T start,
        T goal,
        Neighbors<T> neighbors)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(neighbors);
        var cmp = EqualityComparer<T>.Default;
        if (cmp.Equals(start, goal))
            return [[start]];

        var dist = new Dictionary<T, long>();
        var parents = new Dictionary<T, List<T>>();
        var q = new Queue<T>();
        dist[start] = 0;
        q.Enqueue(start);

        while (q.Count > 0)
        {
            var u = q.Dequeue();
            var du = dist[u];
            if (dist.TryGetValue(goal, out var goalD) && du >= goalD)
                continue;

            foreach (var v in neighbors(u))
            {
                var cand = du + 1;
                if (!dist.TryGetValue(v, out var dv))
                {
                    dist[v] = cand;
                    parents[v] = [u];
                    q.Enqueue(v);
                }
                else if (dv == cand)
                {
                    parents[v].Add(u);
                }
            }
        }

        if (!dist.ContainsKey(goal))
            return [];

        var result = new List<IReadOnlyList<T>>();
        var path = new List<T>();

        void Build(T node)
        {
            path.Add(node);
            if (cmp.Equals(node, start))
            {
                var copy = new T[path.Count];
                for (var i = 0; i < path.Count; i++)
                    copy[i] = path[path.Count - 1 - i];
                result.Add(copy);
            }
            else if (parents.TryGetValue(node, out var ps))
            {
                foreach (var p in ps)
                    Build(p);
            }

            path.RemoveAt(path.Count - 1);
        }

        Build(goal);
        return result;
    }
}
