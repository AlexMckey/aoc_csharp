# McKeyLib.Parse — AoC parsing (Kotlin-style layers)

Fragment parsers: whole `string` piece → `Parsed<T>` (not a char-stream combinator library).

| Layer | Location | Role |
|-------|----------|------|
| **A+** | `Strings/` | `AllInts`, `Lines`, `Blocks`, `SplitInts`, … |
| **B** | `Core` + `Structure` + `Product` | `P.Lines`, `P.Splits`, `P.Blocks`, path errors |
| **C** | `Reflect/` | `P.SplitTo<Point>(",")` via constructor |

- **Examples:** [EXAMPLES.md](EXAMPLES.md) — day-style copy-paste sketches  
- **Backlog:** [FUTURE.md](FUTURE.md) — Shape, grids, Pidgin, …

## Quick start

### A+

```csharp
using McKeyLib.Parse;

input.AllInts();
input.AllLongs();
input.NonEmptyLines();
input.Lines();
input.Blocks();
input.SplitIntPair(" ");
input.SplitInts(",");
```

### B — declarative

```csharp
// Tuple product + path errors
var point = P.Splits(",", P.Int, P.Int, labels: ["x", "y"]);
var points = input.Parse(P.Lines(point));
// Error at Line[1].y: 'oops' is not Int

// Record via Create
record Point(int X, int Y);
var pts = input.Parse(P.Lines(P.Splits(",", P.Int, P.Int).Map(t => t.Create<Point>())));
// or build directly: P.SplitMap(",", P.Int, P.Int, (x, y) => new Point(x, y))
```

### Blocks (blank-line sections)

Same word as A+ `string.Blocks()` — like `string.Lines()` / `P.Lines(...)`.

```csharp
// Exactly two (or three) heterogeneous blank-line blocks
var (rules, updates) = input.Parse(
    P.Blocks(
        P.Lines(P.Splits(@"\|", P.Int, P.Int).Map(t => t.Create<Rule>())).ToHashSet(),
        P.Lines(P.SplitSeq(",", P.Int).ToArray()).ToList()));

// N homogeneous blocks
var grids = input.Parse(P.Blocks(P.Lines(P.Splits(@"\s+", P.Int, P.Int))));

// N blocks with the same parser, then one different last block
var (body, meta) = input.Parse(
    P.LeadingBlocks(
        P.Lines(P.Splits(@"\s+", P.Int, P.Int)),
        P.MatchMap(@"(meta):\s*(-?\d+)", P.String.Trimmed(), P.Int, static (_, n) => n)));
```

| API | Meaning |
|-----|---------|
| `string.Blocks()` | Raw blank-line string chunks (A+) |
| `P.Blocks(p)` | All blank-line blocks, **same** parser |
| `P.Blocks(p1, p2[, p3])` | Fixed arity, **different** parsers per block |
| `P.LeadingBlocks(body, last)` | All but last → `body`; last → `last` |

### C — reflection (records / primary ctor)

```csharp
record Point(int X, int Y);
var points = input.Parse(P.Lines(P.SplitTo<Point>(@",\s*")));
```

Scalars only for C: `int`, `long`, `double`, `float`, `string`, `char`, `bool` (+ nullable).

## Day integration

```csharp
public override Data Parse(string input)
{
    var row = P.Splits(@"\s+", P.Long, P.Long);
    var rows = input.Parse(P.Lines(row));
    return rows.Unzip().Create<Data>();
}
```

### Construction helpers

| API | Role |
|-----|------|
| `tuple.Create<T>()` | `McKeyLib.Collections` — build record from value-tuple |
| `parser.Map(t => t.Create<T>())` | Same on a tuple `Parser` (preferred) |
| `P.SplitMap` / `P.MatchMap` | Build in the product itself |
| `P.SplitTo<T>` / `P.MatchTo<T>` | Reflect (layer C) |
| `.ToList()` / `.ToArray()` / `.ToHashSet()` | Materialize `Parser<IReadOnlyList<T>>` |

> C# cannot do `parser.As<Rule>()` with a single type argument on a delegate `Parser<(TA,TB)>` — use `Map` + `Create`.

### Product naming (B / C)

| Role | API |
|------|-----|
| Split → value-tuple | `P.Splits` |
| Split + build | `P.SplitMap` |
| Split → record (reflect) | `P.SplitTo<T>` |
| Regex groups → tuple | `P.Matches` |
| Regex + build | `P.MatchMap` |
| Regex → record (reflect) | `P.MatchTo<T>` |

## Phase 3 (if needed later) — not implemented

Documented with examples in [FUTURE.md](FUTURE.md):

1. **Source generator** — compile-time `SplitTo<T>`
2. **String DSL / Shape `"{}|{}"`** — template sugar
3. **Pidgin/Superpower** — char-stream for nested grammars only
4. **Grid A+** — `AsGrid` / `AsSparseGrid`
5. **IDE snippets** — Live templates for common patterns

Prefer staying on A/B/C (+ `Blocks` / `LeadingBlocks`) until a concrete day is painful.
