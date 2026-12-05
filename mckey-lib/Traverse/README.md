# Traverse — graph search for Advent of Code

Namespace: `McKeyLib.Traverse`.

Generic over node type `T` (`Pos`, `(Pos, Dir)`, custom state, …). Algorithms take a
**neighbors callback** at the call site. Map-aware steps use `Grid.Near` / `MapGrid.Near` —
nothing here hangs search methods on grid storage.

## Neighbors type aliases (delegates)

C# equivalent of Kotlin `typealias` / Scala `type`:

```csharp
// defined in Neighbors.cs
public delegate IEnumerable<T> Neighbors<T>(T node) where T : notnull;
public delegate IEnumerable<(T Neighbor, long Cost)> NeighborsWithCost<T>(T node) where T : notnull;
```

```csharp
Neighbors<Pos> open = p => g.Near(p, Dirs.Axis, static (_, c) => c != '#');
NeighborsWithCost<Pos> weighted = p => open(p).Select(n => (n, 1L));
```

Costs are always **`long`**.

## API

| Need | Use |
|------|-----|
| Unweighted distance / path | `Bfs.Search(start, neighbors, target)` |
| Flood fill | `Bfs.Flood` / `Bfs.FloodMulti` |
| Multi-source distances | `Bfs.SearchMulti(starts, neighbors)` |
| Count / list shortest unweighted paths | `Bfs.CountShortestPaths` / `Bfs.AllShortestPaths` |
| Weighted | `Dijkstra.Search` |
| Heuristic goal | `AStar.Search` |
| Connected components | `Components.Find` |
| Discovery / all simple paths | `Dfs.Discover` / `Dfs.FindAllSimplePathsTo` |
| Dependency order | `TopoSort.Kahn` / `TopoSort.FromEdges` |

### `PathResult<T>`

| Member | Role |
|--------|------|
| `Found` / `TryGetGoal` / `Goal` | goal node (`Goal` throws if not found; works for value types) |
| `Dist` | `IReadOnlyDictionary<T, long>` cost from start(s) |
| `Prev` | predecessor map (starts have no entry) |
| `DistanceTo` / `PathTo` / `PathToGoal` / `PathWithCosts` | helpers |

Factories: `PathResult<T>.Hit(goal, dist, prev)` / `.Miss(dist, prev)`.

## With `Grid`

```csharp
using McKeyLib.Geometry;
using McKeyLib.Grid;
using McKeyLib.Traverse;

var g = CharGrid.ParseLines(["S.#", "..E"]);
var start = g.Find('S')!.Value;
var end = g.Find('E')!.Value;
Neighbors<Pos> open = p => g.Near(p, Dirs.Axis, static (_, c) => c != '#');

var r = Bfs.Search(start, open, end);
var steps = r.DistanceTo(end);       // 3
var path = r.PathTo(end);
var area = Bfs.Flood(start, open).Count;

// stop by distance
Bfs.Search(start, open, (_, d) => d >= 10);

// multi-source: distance to nearest wall
var fromWalls = Bfs.SearchMulti(g.FindAll('#'), open);

// weighted / A*
NeighborsWithCost<Pos> w = p => open(p).Select(n => (n, 1L));
var d = Dijkstra.Search(start, w, end);
var a = AStar.Search(start, w, h: p => p.Manhattan(end), end);

// regions (same letter)
var regions = Components.Find(
    g.Select(t => t.Pos),
    p => g.Near(p, Dirs.Axis, (from, c) => EqualityComparer<char>.Default.Equals(c, g[from])));

// topo: edge A→B means A before B
TopoSort.FromEdges([("A", "B"), ("B", "C")]);
```

## Goal overloads

```csharp
Bfs.Search(start, nb);                    // full flood, Goal == null
Bfs.Search(start, nb, target);            // stop at target
Bfs.Search(start, nb, n => predicate(n));
Bfs.Search(start, nb, (n, d) => d >= k);
```

## Not in this module (yet)

- 0-1 BFS, bidirectional BFS
- Union–Find, Bellman–Ford, Floyd–Warshall
- Dense `bool[W*H]` visited helpers
- Search methods on `Grid` / `MapGrid`

## Files

```
Traverse/
  Neighbors.cs      # Neighbors / NeighborsWithCost delegates
  PathResult.cs
  Bfs.cs
  Dijkstra.cs
  AStar.cs
  Dfs.cs
  Components.cs
  TopoSort.cs
  README.md
```
