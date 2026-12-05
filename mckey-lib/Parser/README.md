# McKeyLib.Parser — type-first façade

Namespace: **`McKeyLib.Parser`**. Builds on **`McKeyLib.Parse`** (does not replace it).

Use **one** entry style per file:

```csharp
using McKeyLib.Parser;   // type-first P.Tup / P.Seq / …
// Do NOT also: using McKeyLib.Parse;
// — name clash on P, and dual Map/ToList extensions
```

| Layer | Role |
|-------|------|
| **Parse** (existing) | Explicit parsers, product, structure, reflect |
| **Parser** (this) | Type-args sugar: `Of` / `Tup` / `Seq` / `Match` / `Shape` / `Rec` |

## Quick start

```csharp
using McKeyLib.Parser;

// Day 05 style
var p = P.Blocks(
    P.Lines(P.Tup<int, int>(@"\|")).ToHashSet(),
    P.Lines(P.List<int>(","))
);
var (rules, prints) = p.Parse(text);

// synonyms
P.Int == P.Of<int>();
P.Pair<int>("|") == P.Tup<int, int>("|");
```

Call style (this module): **`parser.Parse(text)`**.  
Old module still has **`text.Parse(parser)`**.

## API map

| Need | API |
|------|-----|
| Atom by type | `P.Of<T>()`, `P.Int` / `P.Long` / `P.Pos` / … |
| Register custom atom | `P.Register<MyT>(parser)` |
| Heterogeneous fields + delim | `P.Tup<T1,T2>(delim)` … up to 6 |
| Same-type 2 / 3 fields | `P.Pair<T>(delim)`, `P.Triple<T>(delim)` |
| Homogeneous tokens | `P.Seq<T>(delim)` → `IReadOnlyList<T>` |
| Concrete collections | `P.List<T>`, `P.Set<T>`, `P.Array<T>` |
| Regex groups | `P.Match<T1,T2>(pattern)` |
| Template (sugar over Match) | `P.Shape<T1,T2>("{}|{}")` |
| Reflect record | `P.Rec<T>(delim)`, `P.RecMatch<T>(pattern)`, `P.ShapeRec<T>("{}|{}")` |
| Lines / blocks | `P.Lines`, `P.Blocks`, `P.LeadingBlocks` |
| Materialize | `.ToList()` / `.ToHashSet()` / `.ToArray()` / `.Map` |

### Seq vs List / Set / Array

| | When |
|--|------|
| **`P.Seq<T>`** | Default intermediate; flexible; chain `.ToList()` if needed |
| **`P.List` / `Set` / `Array`** | Day `Data` wants that concrete type **now** (shorter than `.ToList()`) |

Recommendation: use **`List`/`Set` at the boundary** of a block you store; keep **`Seq`** inside composites you map further.

## Adding types to `Of<T>` (e.g. Pos)

**1. Built-in registration (already done for `Pos`):**

```csharp
// in P static ctor
Register(PosParser);
// → P.Of<Pos>() and P.Pos
```

**2. Your type in day code / library:**

```csharp
P.Register<Dir>(s =>
    DirExtensions.TryFromChar(s.Trim()[0], out var d)
        ? Parsed<Dir>.Success(d)
        : Parsed<Dir>.Fail("not Dir"));

var p = P.Seq<Dir>(""); // uses registry
```

**3. Implement `IParsable<T>`** on the type — `Of<T>` picks it up without `Register` (common numerics already work).

Priority: **custom registry → string/char → IParsable**.

## Shape vs Match

| | `Match` | `Shape` |
|--|---------|---------|
| Input | raw regex with `(groups)` | template `"{}|{}"` / `"{[^|]+}"` |
| Escaping | you own it | literals auto-escaped |
| Power | full regex | holes + optional `{subpattern}` |
| Use when | complex / already have regex | flat human-readable lines |

```csharp
// equivalent for simple cases:
P.Match<int, int>(@"^(-?\d+)\|(-?\d+)$")
P.Shape<int, int>("{}|{}")   // → ^(.+?)\|(.+?)$ then Of<int> on groups
```

Shape is **not** a different engine — it **compiles a template to a Match pattern**.

## Attributes + source generator (vision, not implemented)

Declarative schema on the **result type**; generator emits `Parser<T>` at compile time (zero reflect at runtime).

```csharp
// --- what you write ---
[ParseBlocks]
public sealed partial record Day05Data(
    [ParseLines, ParseSplit("|")] HashSet<Rule> Rules,
    [ParseLines, ParseSplit(",")] List<List<int>> Prints);

[ParseSplit("|")]
public sealed partial record Rule(int Before, int After);

// --- generated (sketch) ---
partial record Day05Data
{
    public static Parser<Day05Data> Parser { get; } =
        P.Blocks(
            P.Lines(P.Rec<Rule>(@"\|")).ToHashSet(),
            P.Lines(P.List<int>(","))
        ).Map(t => new Day05Data(t.Item1, t.Item2));
}

// day
var data = Day05Data.Parser.Parse(text);
```

Alternative attribute style (single shape string):

```csharp
[ParseShape("{}|{}")]
public sealed partial record Rule(int Before, int After);
// generates: P.ShapeRec<Rule>("{}|{}") or Tup + ctor
```

| Approach | Pros | Cons |
|----------|------|------|
| **Type-first `P.*` (this module)** | No gen, IDE-friendly, flexible | Schema lives in Parse method |
| **Attributes + generator** | Schema next to types, AOT-friendly | Build complexity, harder nested cases |
| **Reflect `P.Rec`** | Zero gen, short | Scalars only, runtime cost |

Attributes shine when many days share the same DTO shapes; for AoC, **type-first `P` is usually enough**.

## Relation to old `Parse`

```
text ──► McKeyLib.Parser.P.* ──► McKeyLib.Parse.P.* ──► Parsed<T>
              (sugar)                 (engine)
```

Escape hatch: drop to `McKeyLib.Parse` for custom field parsers, `SplitMap` builds, etc.

## Files

```
Parser/
  P.Atoms.cs        Of, Register, Int/Long/Pos, …
  P.Product.cs      Tup, Pair, Triple, Match, Rec
  P.Seq.cs          Seq, List, Set, Array
  P.Structure.cs    Lines, Blocks, LeadingBlocks
  P.Shape.cs        Shape, ShapeRec, TemplateToPattern
  ParserRun.cs      p.Parse / TryParse, ToList/Map re-exports
  README.md
```
