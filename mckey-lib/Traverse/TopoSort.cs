namespace McKeyLib.Traverse;

/// <summary>Topological order of a directed graph (Kahn).</summary>
public static class TopoSort
{
    /// <summary>
    /// Topological order. <paramref name="successors"/>(u) = nodes v with edge u → v
    /// (<b>u before v</b> in a valid order). Returns <c>null</c> if a cycle is detected.
    /// </summary>
    public static IReadOnlyList<T>? Kahn<T>(IEnumerable<T> nodes, Neighbors<T> successors)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(nodes);
        ArgumentNullException.ThrowIfNull(successors);

        var all = new HashSet<T>();
        foreach (var n in nodes)
            all.Add(n);

        var succ = new Dictionary<T, List<T>>();
        foreach (var u in all.ToList())
        {
            var vs = successors(u).ToList();
            succ[u] = vs;
            foreach (var v in vs)
                all.Add(v);
        }

        foreach (var u in all)
        {
            if (!succ.ContainsKey(u))
                succ[u] = successors(u).ToList();
        }

        var indeg = all.ToDictionary(u => u, _ => 0);
        foreach (var u in all)
        {
            foreach (var v in succ[u])
                indeg[v]++;
        }

        var q = new Queue<T>();
        foreach (var u in all)
        {
            if (indeg[u] == 0)
                q.Enqueue(u);
        }

        var order = new List<T>(all.Count);
        while (q.Count > 0)
        {
            var u = q.Dequeue();
            order.Add(u);
            foreach (var v in succ[u])
            {
                var d = indeg[v] - 1;
                indeg[v] = d;
                if (d == 0)
                    q.Enqueue(v);
            }
        }

        return order.Count == all.Count ? order : null;
    }

    /// <summary>
    /// Topological sort from directed edges <c>(from, to)</c> meaning from → to (from before to).
    /// Nodes are inferred from endpoints. <c>null</c> if cycle.
    /// </summary>
    public static IReadOnlyList<T>? FromEdges<T>(IEnumerable<(T From, T To)> edges)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(edges);

        var succ = new Dictionary<T, List<T>>();
        var nodes = new HashSet<T>();
        foreach (var (u, v) in edges)
        {
            nodes.Add(u);
            nodes.Add(v);
            if (!succ.TryGetValue(u, out var list))
            {
                list = [];
                succ[u] = list;
            }

            list.Add(v);
            succ.TryAdd(v, []);
        }

        return Kahn(nodes, u => succ.TryGetValue(u, out var list) ? list : []);
    }
}

