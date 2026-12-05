namespace McKeyLib.Traverse;

/// <summary>Connected components under undirected neighborhood.</summary>
public static class Components
{
    /// <summary>
    /// Connected components among <paramref name="nodes"/> under undirected <paramref name="neighbors"/>.
    /// Only edges that stay inside the remaining set are followed
    /// (typical AoC garden / letter regions).
    /// </summary>
    public static IReadOnlyList<HashSet<T>> Find<T>(IEnumerable<T> nodes, Neighbors<T> neighbors)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(nodes);
        ArgumentNullException.ThrowIfNull(neighbors);

        var remaining = nodes.ToHashSet();
        var result = new List<HashSet<T>>();

        while (remaining.Count > 0)
        {
            var start = remaining.First();
            Neighbors<T> filtered = a => neighbors(a).Where(remaining.Contains);
            var flood = Bfs.Flood(start, filtered);
            remaining.ExceptWith(flood);
            result.Add(flood);
        }

        return result;
    }
}
