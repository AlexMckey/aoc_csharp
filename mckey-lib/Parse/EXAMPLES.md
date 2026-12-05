# McKeyLib.Parse — usage examples

Copy-paste oriented sketches for Advent of Code days.  
API reference: [README.md](README.md) · backlog: [FUTURE.md](FUTURE.md)

```csharp
using McKeyLib.Collections;
using McKeyLib.Parse;
```

---

## 1. Layer A+ — one-liners (no `Parser`)

Best when the format is trivial and you do not need path errors.

```csharp
// All signed ints in noisy text
var nums = "x=-3 y=10".AllInts();          // [-3, 10]
var longs = input.AllLongs();

// Lines / blocks
var lines = input.Lines();                 // keeps blanks
var nonEmpty = input.NonEmptyLines();
var blocks = input.Blocks();               // split on blank lines

// Pairs
var (a, b) = "3  7".SplitIntPair();
var pairs = "1 2 3 4".IntPairs();          // [(1,2), (3,4)]

// Split to numbers
var row = "1,2,3".SplitInts(",");
```

---

## 2. Day 01 style — two columns → two lists

```text
3   4
4   3
2   5
```

```csharp
public readonly record struct Data(List<long> Left, List<long> Right);

public override Data Parse(string input)
{
    var row = P.Splits(@"\s+", P.Long, P.Long);
    return input.Parse(P.Lines(row)).Unzip().Create<Data>();
}
```

Same with explicit build:

```csharp
var row = P.SplitMap(@"\s+", P.Long, P.Long, (a, b) => (a, b));
```

---

## 3. Day 05 style — two blocks (rules + updates)

```text
47|53
97|13

75,47,61
97,61,53
```

```csharp
record Rule(int Before, int After);
readonly record struct Data(HashSet<Rule> Rules, List<int[]> Updates);

public override Data Parse(string input) => input.Parse(
    P.Blocks(
        P.Lines(P.Splits(@"\|", P.Int, P.Int).Map(t => t.Create<Rule>())).ToHashSet(),
        P.Lines(P.SplitSeq(",", P.Int).ToArray()).ToList()
    ).Map(t => t.Create<Data>()));
```

Alternatives for `Rule`:

```csharp
// Reflect C (scalars only)
P.Lines(P.SplitTo<Rule>(@"\|"))

// Explicit SplitMap
P.SplitMap(@"\|", P.Int, P.Int, (a, b) => new Rule(a, b))

// Map + Create
P.Splits(@"\|", P.Int, P.Int).Map(t => t.Create<Rule>())
```

---

## 4. Homogeneous blocks

```text
1
2

3
4
```

```csharp
// Each block → list of ints
var blocks = input.Parse(P.Blocks(P.NonEmptyLines(P.Int)));
// blocks[0] == [1,2], blocks[1] == [3,4]
```

---

## 5. N same blocks + different last (`LeadingBlocks`)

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
        last: P.MatchMap(
            @"(meta):\s*(-?\d+)",
            P.String.Trimmed(),
            P.Int,
            static (_, n) => n)));
// grids.Count == 2, meta == 99
```

Single block → empty body, only `last` is parsed.

---

## 6. Three heterogeneous blocks

```text
title

1
2

x,y
```

```csharp
var (title, nums, pair) = input.Parse(
    P.Blocks(
        P.String.Trimmed(),
        P.NonEmptyLines(P.Int),
        P.Splits(",", P.String.Trimmed(), P.String.Trimmed())));
```

---

## 7. Regex line (`Matches` / `MatchMap` / `MatchTo`)

```csharp
// groups → tuple
var line = P.Matches(@"(\w+)=(-?\d+)", P.String.Trimmed(), P.Int);

// groups → build
var named = P.MatchMap(
    @"(\w+)=(-?\d+)",
    P.String.Trimmed(),
    P.Int,
    (name, n) => (name, n));

// reflect
record Sensor(string Name, int Value);
P.Lines(P.MatchTo<Sensor>(@"(\w+)=(-?\d+)"));
```

---

## 8. Path errors

```csharp
var point = P.Splits(",", P.Int, P.Int, labels: ["x", "y"]);
var err = "1, 2\n4, oops".TryParse(P.Lines(point));
// Line[1].y: 'oops' is not Int
```

---

## 9. When to use which layer

| Situation | Prefer |
|-----------|--------|
| Few numbers / quick hack | **A+** (`AllInts`, `Lines`) |
| Structured day, need errors | **B** (`P.Lines`, `Splits`, `Blocks`) |
| Flat record, scalar fields only | **C** `P.SplitTo<T>` / `MatchTo<T>` |
| Two different blank-line parts | `P.Blocks(p1, p2)` |
| N same blocks | `P.Blocks(p)` |
| N same + different tail | `P.LeadingBlocks` |
| Regex-shaped line | `P.Matches` / `MatchMap` / `MatchTo` |

### Building records from tuple parsers

```csharp
// preferred
P.Splits(",", P.Int, P.Int).Map(t => t.Create<Point>());

// or build in product
P.SplitMap(",", P.Int, P.Int, (x, y) => new Point(x, y));

// reflect
P.SplitTo<Point>(",");
```
