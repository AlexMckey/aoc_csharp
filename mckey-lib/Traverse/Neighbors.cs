namespace McKeyLib.Traverse;

/// <summary>
/// Unweighted adjacency: node → neighbors.
/// C# equivalent of Kotlin <c>typealias Neighbors&lt;A&gt;</c> / Scala <c>type Neighbors[A]</c>.
/// </summary>
/// <example>
/// <code>
/// Neighbors&lt;Pos&gt; open = p =&gt; g.Near(p, Dirs.Axis, static (_, c) =&gt; c != '#');
/// var r = Bfs.Search(start, open, end);
/// </code>
/// </example>
public delegate IEnumerable<T> Neighbors<T>(T node) where T : notnull;

/// <summary>
/// Weighted adjacency: node → (neighbor, non-negative edge cost) pairs.
/// C# equivalent of Kotlin <c>NeighborsWithWeight</c> / Scala <c>NeighborsWithCost</c>.
/// </summary>
public delegate IEnumerable<(T Neighbor, long Cost)> NeighborsWithCost<T>(T node)
    where T : notnull;
