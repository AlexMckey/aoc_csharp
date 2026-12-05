namespace McKeyLib.Traverse;

/// <summary>
/// Outcome of a graph search / flood over nodes of type <typeparamref name="T"/>.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item><see cref="Found"/> / <see cref="TryGetGoal"/> — first node matching <c>isGoal</c>.</item>
/// <item><see cref="Dist"/> — cost from the start set (unweighted hop-count for BFS).</item>
/// <item><see cref="Prev"/> — predecessor for path reconstruction; starts have no entry.</item>
/// </list>
/// Contracts: every start is in <see cref="Dist"/> with cost <c>0</c>;
/// <c>PathTo(start)</c> yields a single-element list; unreachable → <c>null</c> / absent.
/// </remarks>
public sealed class PathResult<T> where T : notnull
{
    private readonly T _goal;

    private PathResult(
        bool found,
        T goal,
        IReadOnlyDictionary<T, long> dist,
        IReadOnlyDictionary<T, T> prev)
    {
        Found = found;
        _goal = goal;
        Dist = dist;
        Prev = prev;
    }

    /// <summary>Successful search that stopped at <paramref name="goal"/>.</summary>
    public static PathResult<T> Hit(
        T goal,
        IReadOnlyDictionary<T, long> dist,
        IReadOnlyDictionary<T, T> prev) =>
        new(found: true, goal, dist, prev);

    /// <summary>Full flood / no goal matched (<see cref="Found"/> is false).</summary>
    public static PathResult<T> Miss(
        IReadOnlyDictionary<T, long> dist,
        IReadOnlyDictionary<T, T> prev) =>
        new(found: false, goal: default!, dist, prev);

    /// <summary>Whether a goal node was found.</summary>
    public bool Found { get; }

    /// <summary>Distance / cost from the start set to each reached node.</summary>
    public IReadOnlyDictionary<T, long> Dist { get; }

    /// <summary>Predecessor of each non-start node on a shortest path.</summary>
    public IReadOnlyDictionary<T, T> Prev { get; }

    /// <summary>Goal node when <see cref="Found"/>; otherwise throws.</summary>
    /// <exception cref="InvalidOperationException">When no goal was found.</exception>
    public T Goal =>
        Found ? _goal : throw new InvalidOperationException("Search did not find a goal node.");

    /// <summary>Attempts to get the goal node.</summary>
    public bool TryGetGoal(out T goal)
    {
        if (Found)
        {
            goal = _goal;
            return true;
        }

        goal = default!;
        return false;
    }

    /// <summary>Cost from the start set to <paramref name="node"/>, if reached.</summary>
    public long? DistanceTo(T node) =>
        Dist.TryGetValue(node, out var d) ? d : null;

    /// <summary>Path from a start to <paramref name="node"/> (inclusive), if reachable.</summary>
    public IReadOnlyList<T>? PathTo(T node)
    {
        if (!Dist.ContainsKey(node))
            return null;

        var path = new List<T>();
        var cur = node;
        while (true)
        {
            path.Add(cur);
            if (!Prev.TryGetValue(cur, out var p))
                break;
            cur = p;
        }

        path.Reverse();
        return path;
    }

    /// <summary>Path to the goal, if a goal was found.</summary>
    public IReadOnlyList<T>? PathToGoal() =>
        Found ? PathTo(_goal) : null;

    /// <summary>Path nodes paired with cumulative cost from the start set.</summary>
    public IReadOnlyList<(T Node, long Cost)>? PathWithCosts(T node)
    {
        var path = PathTo(node);
        if (path is null)
            return null;
        return path.Select(n => (n, Dist[n])).ToList();
    }

    /// <summary><see cref="PathWithCosts"/> for the goal node, if any.</summary>
    public IReadOnlyList<(T Node, long Cost)>? PathWithCostsToGoal() =>
        Found ? PathWithCosts(_goal) : null;
}
