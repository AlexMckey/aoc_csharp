# Geometry — discrete 2D lattice primitives

| Type | Role |
|------|------|
| `Pos` | point / vector (`X`, `Y`; grid y-down) |
| `Dir` | unit compass direction (enum, 8-way, no standstill) |
| `Dirs` | `Axis` / `Diag` / `All8` groups |
| `Box` | inclusive axis-aligned AABB (`Min`/`Max`; may be empty) |
| `Walker` | agent `(Pos, Dir)`: `Step`, turns, `WalkWhile` |

Namespace: `McKeyLib.Geometry`.

## Conventions

- **x** increases right, **y** increases **down** (AoC map default).
- `Dir` has **no** standstill; facing is always a unit step.
- Neighbors: `Dirs.Axis` / `Dirs.All8` are **`Dir[]`** (LINQ-friendly); use with `p + d` or `g.Near(p, Dirs.Axis)`.
- No natural sort on `Pos` — for reading order: `OrderBy(p => p.Y).ThenBy(p => p.X)`.
- Map storage / map-aware near / pathfinding: future `Grid` module.

## Core usage

```csharp
var p = new Pos(3, 5);
var q = p + Dir.E;
var d = p.Manhattan(q);

foreach (var dir in Dirs.Axis)
{
    var n = p + dir;
    // BFS edge if in bounds
}

// Guard / robot
var w = new Walker(start, Dir.N);
w = blocked ? w.TurnR() : w.Step();
var seen = new HashSet<Walker>(); // loop = same pos and facing

// Inclusive AABB
var box = Box.Of(a, b);
var map = Box.FromSize(width, height); // (0,0)..=(w-1,h-1)
if (p.In(box)) { /* ... */ }
foreach (var cell in box) { /* row-major */ }
```

## Box vs Rect

In C# the type is **`Box`** (same as Kotlin/Scala). Rust uses `Rect` only because
`Box` collides with `std::boxed::Box` — that does not apply here.

- Corners **inclusive**; empty = inverted bounds (`Box.Empty`)
- `Union` / `Intersect` / `Inflate` / `Deflate` / `ExpandToInclude`
- `Bounding` / `.BoundingBox()` over points

## Rotations

Grid y-down (default):

- `Pos`: `RotL` → `(Y, -X)`, `RotR` → `(-Y, X)`, `Flip` → `(-X, -Y)`
- `Dir`: 8-ring index (`N → NE → E → …`); `RotR` = +90°, `RotR45` = +45°

## Parse

```csharp
Pos.Parse("1,2");      // also "1;2", "(1,2)"
DirExtensions.TryFromChar('^', out var dir);  // ^>v<, URDL, NESW
```

## Future

- **`Pos.Ray(Dir)`** — infinite lattice ray `p, p+d, p+2d, …` (geometry only; no cell values).
  Map-aware rays stay on `Grid.Ray` / `MapGrid.Ray` (word-search, beams).
- Lattice lines, shoelace, Pick’s theorem
- `Pos3` / `Dir3` when needed
- `IComparable<Pos>` / `PosComparer.RowMajor` if a day needs SortedSet
