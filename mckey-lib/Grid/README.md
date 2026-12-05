# Grid — dense and sparse 2D maps

Namespace: `McKeyLib.Grid`. Built on `McKeyLib.Geometry` (`Pos`, `Dir`, `Dirs`, `Box`).

| Type | Storage | `Contains(p)` means |
|------|---------|---------------------|
| `Grid<T>` | flat `T[]`, origin `(0,0)`, row-major | geometric in-bounds |
| `MapGrid<T>` | `Dictionary<Pos,T>` + `Box Bounds` | **key present** |

Both are **mutable**. Use `Clone()` for snapshots. Pathfinding is **not** here — use `Near` at the call site with `McKeyLib.Traverse` (`Bfs`, `Dijkstra`, …).

## Dense `Grid<T>`

```csharp
var g = CharGrid.ParseLines(["#..", ".#.", "..E"]);
g[new Pos(1, 0)] = 'X';

foreach (var n in g.Near(start, Dirs.Axis, static (_, c) => c != '#'))
    queue.Enqueue(n);

// BFS visited (prefer over HashSet on dense maps)
var visited = new bool[g.Width * g.Height];
var i = g.IndexOf(p); // y*W+x
```

Factories: `Fill`, `FillWith`, `FromRows`, `FromValues`, `CharGrid.Parse` / `ParseLines`.

### Ray (word-search / beams)

```csharp
// inclusive start → until out of bounds (dense) or missing key (sparse)
foreach (var (p, ch) in g.Ray(start, Dir.SE)) { /* ... */ }

// fixed word (e.g. 2024 day 4) — often a local Match helper is clearer:
// g.Ray(start, d).Take(word.Length).Select(t => t.Value) ...
```

Map-aware only. Infinite coordinate rays (`Pos.Ray`) are planned under Geometry, not here.

## Sparse `MapGrid<T>`

```csharp
var walls = CharMapGrid.ParseSkip(input); // skip '.' and ' ' by default
// or: CharMapGrid.ParseSkipLines(lines, c => c == '.');

walls.Contains(p);        // key present
walls.Bounds.Contains(p); // inside envelope (holes allowed)

walls[new Pos(-2, 5)] = '#'; // expands Bounds any direction
```

`ParseSkip` keeps the **full input rectangle** as `Bounds` even when corners were skipped.

## Semantics (important)

| Check | Dense | Sparse |
|-------|-------|--------|
| In playable rectangle | `g.Contains(p)` | `m.Bounds.Contains(p)` |
| Has a stored cell | always if in bounds | `m.Contains(p)` |
| Neighbors | in-bounds cells | **only stored keys** |

## Performance

| Op | Dense | Sparse |
|----|-------|--------|
| get/set | O(1) array | O(1) amortized hash |
| full scan | O(W·H) | O(keys) |
| clone | O(W·H) | O(keys) |
| many updates | mutate in place; CA → double-buffer two grids | mutate dict |

**Anti-pattern:** cloning the whole dense grid per cell write in a multi-tick loop.

## Not in this module

- BFS / Dijkstra / A\* → `McKeyLib.Traverse`
- BitGrid, GridBuilder, 3D
- Rotations/orientations (phase 2)
- Map-aware UI / Spectre rendering
