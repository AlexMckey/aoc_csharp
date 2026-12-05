namespace McKeyLib.Traverse;

/// <summary>
/// Depth-first search: discovery order and simple-path enumeration.
/// Prefer <see cref="Bfs"/> for shortest paths.
/// </summary>
public static class Dfs
{
    /// <summary>
    /// Iterative DFS discovery (depth ≠ BFS distance). Early-stops on <paramref name="isGoal"/>.
    /// </summary>
    public static PathResult<T> Discover<T>(
        T start,
        Neighbors<T> neighbors,
        Func<T, bool>? isGoal = null)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(neighbors);

        var dist = new Dictionary<T, long> { [start] = 0 };
        var prev = new Dictionary<T, T>();
        var stack = new Stack<T>();
        stack.Push(start);

        while (stack.Count > 0)
        {
            var u = stack.Pop();
            var du = dist[u];
            if (isGoal is not null && isGoal(u))
                return PathResult<T>.Hit(u, dist, prev);

            foreach (var v in neighbors(u))
            {
                if (!dist.TryAdd(v, du + 1))
                    continue;
                prev[v] = u;
                stack.Push(v);
            }
        }

        return PathResult<T>.Miss(dist, prev);
    }

    /// <summary>
    /// All simple paths from <paramref name="start"/> to nodes matching <paramref name="isGoal"/>
    /// (no vertex reuse on a path). Can be exponential — optional <paramref name="maxDepth"/>
    /// (edge count) caps search.
    /// </summary>
    public static IReadOnlyList<IReadOnlyList<T>> FindAllSimplePaths<T>(
        T start,
        Neighbors<T> neighbors,
        Func<T, bool> isGoal,
        int maxDepth = int.MaxValue)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(neighbors);
        ArgumentNullException.ThrowIfNull(isGoal);
        ArgumentOutOfRangeException.ThrowIfNegative(maxDepth);

        if (isGoal(start))
            return [[start]];

        var result = new List<IReadOnlyList<T>>();
        var path = new List<T> { start };
        var onPath = new HashSet<T> { start };

        void Recurse(T u)
        {
            if (path.Count - 1 >= maxDepth)
                return;

            foreach (var v in neighbors(u))
            {
                if (!onPath.Add(v))
                    continue;
                path.Add(v);
                if (isGoal(v))
                    result.Add(path.ToList());
                else
                    Recurse(v);
                path.RemoveAt(path.Count - 1);
                onPath.Remove(v);
            }
        }

        Recurse(start);
        return result;
    }

    /// <summary>All simple paths from <paramref name="start"/> to <paramref name="goal"/>.</summary>
    public static IReadOnlyList<IReadOnlyList<T>> FindAllSimplePathsTo<T>(
        T start,
        T goal,
        Neighbors<T> neighbors,
        int maxDepth = int.MaxValue)
        where T : notnull
    {
        var cmp = EqualityComparer<T>.Default;
        return FindAllSimplePaths(start, neighbors, n => cmp.Equals(n, goal), maxDepth);
    }
}
