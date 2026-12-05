# McKeyLib.Parse — future ideas

Backlog of declarative-parse features **not required yet**. Each entry: motivation, how day code would look, difference from today, rough priority.

Status key: `idea` · `when-pain` · `wont-default`

---

## Implemented recently (reference)

These used to be “gaps”; kept here so FUTURE stays comparable.

| Feature | Day code now |
|---------|----------------|
| Heterogeneous blank-line blocks | `P.Blocks(pRules, pUpdates)` |
| Homogeneous blank-line blocks | `P.Blocks(p)` |
| N same blocks + different last | `P.LeadingBlocks(body, last)` |
| Tuple default product | `P.Splits("\|", P.Int, P.Int)` → `(int,int)` |
| Record from tuple parser | `.Map(t => t.Create<Rule>())` |
| Collection materialize | `.ToList()` / `.ToArray()` / `.ToHashSet()` on list parsers |

### Day 05 style (rules + updates)

```csharp
record Rule(int Before, int After);
readonly record struct Data(HashSet<Rule> Rules, List<int[]> Updates);

public override Data Parse(string input) => input.Parse(
    P.Blocks(
        P.Lines(P.Splits(@"\|", P.Int, P.Int).Map(t => t.Create<Rule>())).ToHashSet(),
        P.Lines(P.SplitSeq(",", P.Int).ToArray()).ToList()
    ).Map(t => t.Create<Data>()));
```

**Before:** `input.Blocks()` + index / two `Parse` calls + manual `new Data(...)`.

### N identical blocks, then one different tail

Example input (grids + footer):

```text
1 2
3 4

5 6
7 8

meta: 99
```

```csharp
var row = P.Splits(@"\s+", P.Int, P.Int);
var (grids, meta) = input.Parse(
    P.LeadingBlocks(
        body: P.Lines(row),
        last: P.MatchMap(@"(meta):\s*(-?\d+)", P.String.Trimmed(), P.Int, static (_, n) => n)));
// grids : IReadOnlyList<IReadOnlyList<(int,int)>>
// meta  : int
```

**Vs homogeneous `P.Blocks(p)`:** all blocks same parser.  
**Vs `P.Blocks(p1, p2)`:** fixed arity (exactly 2 or 3 different parsers), not “0..N body + 1 tail”.  
**Vs manual:** no `blocks[..^1]` / `blocks[^1]` indexing and separate loops.

Compose with `Blocks` when the tail is itself multi-part, or map into a record:

```csharp
input.Parse(
    P.LeadingBlocks(
            P.Lines(row),
            P.MatchMap(@"(meta):\s*(-?\d+)", P.String.Trimmed(), P.Int, static (_, n) => n))
        .Map(t => t.Create<Puzzle>())); // if Puzzle(IReadOnlyList<...>, int)
```

---

## 1. `P.Of<T>()` — generic scalar via `ISpanParsable` / `IParsable`

**Priority:** `idea`  
**Why:** drop type-table growth (`Int`/`Long`/…); custom numeric-like types parse the same way.

```csharp
// Future
P.Splits(",", P.Of<int>(), P.Of<long>())
P.Lines(P.Of<int>())

// Today
P.Splits(",", P.Int, P.Long)
P.Lines(P.Int)
```

**Diff:** same fragment model; one generic factory. Reflection layer C could call `Of` internally.

---

## 2. Grid helpers (A+)

**Priority:** `idea` (high AoC ROI, low design risk)

```csharp
// Future
var g = input.AsGrid();              // char[][] or string[]
var d = input.AsDigitGrid();         // int[][]
var s = input.AsSparseGrid();        // Dictionary<(int R, int C), char>
var s2 = input.AsSparseGrid(c => c != '.');

// Today
var g = input.Lines().Select(l => l.ToCharArray()).ToArray();
// sparse: manual double loop
```

**Diff:** not combinators — eager A+ helpers. Orthogonal to `Blocks`/`Splits`.

---

## 3. `Shape` / template holes (`"{}"`)

**Priority:** `when-pain`  
**Why:** flat regex-ish lines (`Card 1: 1 2 | 3 4`) without writing a full regex + `MatchMap`.

```csharp
// Future (Claude-style sketch)
P.Lines(P.Shape<Rule>("{}|{}"))
P.Lines(P.Shape<(int Id, string W, string H)>(@"Card\s+{}: {[^|]+}\| {.+}"))

// Today
P.Lines(P.Splits(@"\|", P.Int, P.Int).Map(t => t.Create<Rule>()))
P.Lines(P.MatchMap(@"Card\s+(\d+):\s*([^|]+)\|\s*(.+)",
    P.Int, P.String, P.String,
    (id, w, h) => (id, w, h)))
```

**Diff:** string mini-language + reflection shape; harder to IDE-refactor; wins only on noisy flat lines. Prefer `MatchMap` + `Map` until several days hurt.

---

## 4. `Sequence` with mixed literals (GPT `Int, "|", Int`)

**Priority:** `when-pain`

```csharp
// Future
P.Seq(P.Int, P.Lit("|"), P.Int).Map(t => t.Create<Rule>())

// Today (uniform delimiter)
P.Splits(@"\|", P.Int, P.Int).Map(t => t.Create<Rule>())
```

**Diff:** needed when separators differ per field or alternate parser/literal in non-split ways. Most AoC lines are one delimiter → `Splits` enough.

---

## 5. Fluent collection endings (`.List()` / `.Set()` aliases)

**Priority:** `idea` (cosmetic)

```csharp
// Future
P.Lines(...).Set()
P.Lines(...).List()

// Today
P.Lines(...).ToHashSet()
P.Lines(...).ToList()
```

**Diff:** naming only; keep `To*` as C#-idiomatic default.

---

## 6. Nested / non-scalar reflection (layer C++)

**Priority:** `when-pain`

```csharp
// Future
record Hand(List<int> Cards, int Bid);
P.Splits(" ", P.SplitSeq(",", P.Int), P.Int) // product of parsers, not only scalars
// or C: P.SplitTo<Hand>(" ") with nested field parsers by attribute

// Today
P.SplitMap(" ", P.String, P.Int, (cards, bid) =>
    new Hand(cards.Split(',').Select(int.Parse).ToList(), bid));
// C-layer: scalars only
```

**Diff:** richer products without always writing `Map`; more reflection surface area.

---

## 7. Pidgin / Superpower adapter (char-stream)

**Priority:** `wont-default` — only hard days (brackets, expressions, recursive grammar)

```csharp
// Future
Parser<Expr> expr = PidginAdapter.From(PidginExprParser);
var tree = input.Parse(expr);

// Today
// hand-rolled / regex / recursive descent in the day file
```

**Diff:** different model (cursor in string vs whole fragment). Keep fragment `Parser<T>` as default; adapter is escape hatch (see README Phase 3).

---

## 8. Source generator / compile-time `SplitTo<T>`

**Priority:** `wont-default`

```csharp
// Future
[AocRecord] partial record Point(int X, int Y);
// generated: zero-reflection parser

// Today
P.SplitTo<Point>(",")                              // reflection C
P.Splits(",", P.Int, P.Int).Map(t => t.Create<Point>())  // B + Create
```

**Diff:** AOT/speed; more repo complexity. Not worth it until many days + measurable cost.

---

## 9. String DSL (`parser!` / runtime pattern language)

**Priority:** `wont-default`

```csharp
// Future (sketch)
P.Pattern("lines(i32 '|' i32) | lines(sep(i32, ','))")

// Today
P.Blocks(
    P.Lines(P.Splits(@"\|", P.Int, P.Int)).ToHashSet(),
    P.Lines(P.SplitSeq(",", P.Int)).ToList());
```

**Diff:** looks like Rust `aoc-parse`; weak IDE typing unless generated. Prefer composable C# API.

---

## 10. `TrailingBlocks` / middle sentinel / section-by-header

**Priority:** `when-pain`

Symmetric to `LeadingBlocks`:

```csharp
// Future
P.TrailingBlocks(first: headerParser, rest: bodyParser)
P.BlocksByHeader(line => line.StartsWith("Player"), bodyParser)

// Today
// manual split on first blank / first matching line
```

**When:** multi-player blocks, “until blank then notes”, etc.

---

## Decision rule

| Need | Use |
|------|-----|
| Simple lines / splits / 2–3 blocks | **B now** (`Lines`, `Splits`, `Blocks`, `Map`/`Create`) |
| Fast & dirty numbers | **A+** (`AllInts`, `Lines`, …) |
| Flat record from tokens | **C** (`SplitTo`/`MatchTo`) or **B + Map/Create** |
| N same + 1 different | **`LeadingBlocks`** |
| Grids | FUTURE #2 (A+) when added; else manual |
| Nested grammar | FUTURE #7 Pidgin, or day-local code |
| Template sugar | FUTURE #3 only after repeated pain |

Prefer **additive** APIs on the existing fragment `Parser<T>`; do not replace the stack with a micro-DSL or a char-stream library as the default.
