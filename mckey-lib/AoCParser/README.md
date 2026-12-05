# McKeyLib.AocParse

Declarative AoC input parsing. Separate from `McKeyLib.Parse` / `McKeyLib.Parser`.

If `IParse<T>` exists, `input.Parse<T>()` parses automatically. For a custom format, provide `[Fmt]` or `AoCParser.Register`.

Production day parsers assume valid puzzle input. Keep malformed-input checks in tests.

```csharp
using McKeyLib.AocParse;
```

There is no `IParse<string>`. Use `Word`, `Line`, or `Rest`.

## Layers

| Layer | How | Role |
|---|---|---|
| **1** | type-driven + separator ladder | `List<int>`, `List<(int,int)>`, … |
| **2** | `[Fmt]` + source generator | record templates `{field}` / `{field:spec}` |
| **3** | combinators | `SepBy`, `Lines`, `Blocks`, `Glued`, `Many`, `Opt`, `Attempt`, `Cut` |
| **4** | domain parsers next to the type | `Dir`, `Pos`, `Grid<char>` |

Layers 1–2 desugar into Layer 3. Layer 4 is just more registered parsers. The runtime is a
zero-copy `Cursor` window `[pos, lim)` into a newline-normalized origin.

`[Fmt]` is checked in the IDE (diagnostics `AOC001`–`AOC009`) and compiled to an `IParse<T>` by the source generator. Runtime `FmtDerive` remains the fallback (`AoCParser.Fmt<T>`, single-field records without `[Fmt]`).

## Result

```csharp
input.Parse<List<int>>();           // throws ParseException
input.ParseOrError<List<int>>();    // Parsed<List<int>>
```

A failed parse prints line/column, optional field path, the source line, and a caret:

```text
parse error at 2:3 (cnt): expected Int
xx blue
  ^
```

`|` (`Either`) at the same offset merges two “expected …” messages into a flat
`expected one of: A | B | C`. A semantic error is not merged into that list.
`ParseError` stores an absolute offset and the source; line, column, and snippet
are computed only when shown. A detached `new ParseError("…")` has no source and
prints `parse error: …`, not a fake `1:1`.

Leaves restore the cursor when no token is present. That is enough for
`Opt` / `Many` / `|`. A token that started and then failed is committed:
alternatives are not tried. Conversion failures after a token is recognized
(`bool` unknown word, `int`/`long` overflow) are committed — the cursor stays
past the token. Cursor position and commitment are separate: `ParseError.Committed`
is the semantic flag; the cursor may still be restored.

Window-splitting combinators (`SepBy`, `Lines`, `Blocks`, Layer 1 lists)
split the whole window first, then parse independent ranges. If any element
fails, the outer cursor is restored to the start of the collection, but the
error is **committed**. Wrap with `.Attempt()` to restore empty failure.
`.Cut()` marks any failure committed.

`{name?}` optional fields are not in `[Fmt]`. Use Layer-3 `.Opt()` when you need an optional parser.
`Attempt` / `Cut` are Layer 3 only — they are not `[Fmt]` tokens.

## Newlines

Every parse path runs `Cursor.NormalizeNewlines` once (`\r\n` / `\r` → `\n`).
The same conversion is applied to `[Fmt]` templates, so a Windows source file
with CRLF multiline strings still matches LF-normalized input.

Trailing newlines of a fragment are terminators, not empty elements — they are
stripped before the ladder and before splitting a field window.

`Parse` allows leftover trailing newlines. `ParseExact` means: after the parser
runs on **newline-normalized** input, the cursor window is empty.
`Int.ParseExact("42\n")` fails; `List<int>` on `"42\n"` succeeds because Layer 1
eats the trailing LF.

## Whitespace

Leaves **do not** skip leading whitespace. Spacing in a template is exact.

| Token | Meaning |
|---|---|
| a space in the template | one required horizontal space |
| `~` | optional horizontal space (space / tab, not newline) |
| `~~` | literal `~` |
| a pure-whitespace literal (`\n`, two spaces, …) | exact match of those characters |
| `:hws` | collection split on a run of spaces / tabs |
| `:line` | newline separator, empty lines dropped |
| `:blocks` | blank-line separator, empty blocks dropped |
| `:glued` | no separator; repeat the element (newlines between items are skipped) |
| `:comma` | comma-separated chunks with optional spaces/tabs around every chunk, including the start and end of the collection |
| `,` `;` `->` … | exact separator; empty chunks are kept |
| `{xs:', '}` `{xs:" , "}` `{xs:'\\n'}` `{xs:'}'}` | quoted exact separator (`'` or `"`; spaces preserved; `\\n` `\\t` `\\\\`; `\\r` is rejected; `{` / `}` must be quoted) |

There is no `~+`. Write a required space, and `~` after it if extra spaces may
follow (`" ~"`). There are no `\n` / `\n\n` template synonyms — put the actual
newline characters in the template (or in a quoted spec).

Do not use `:nl`, `:ws`, `:lines`, or `:blank`. Named specs are `:hws`, `:line`,
`:blocks`, `:glued`, `:comma`. `:blocks` is a **run** of two or more LFs; extra
blank lines are the separator, not empty elements. To keep empty lines or empty
blocks, use an exact / quoted separator (`{rows:'\n'}`, `{items:'\n\n'}`).

### Leaf parsers

| Parser | Leading skip | Notes |
|---|---|---|
| `int`, `long`, `BigInteger`, `double`, `Digits`, `Bits` | none | Self-delimited. Optional `+`/`-` on numbers (`+123`). Overflow is a committed failure. An incomplete Double exponent (`1e`, `1e+`) is not consumed. |
| `bool` | none | `true` / `false` as a whole word (stops on whitespace). Not self-delimited — `{flag},{n}` isolates to the comma. Unknown word is a committed failure. |
| `Word` | none | Reads until the first whitespace |
| `char` | none | One any character; no rollback on a non-empty window |
| `Dir` | none | Current character only; unknown char is an empty failure |
| `Line` | none | Current physical line, terminator consumed. An empty window is `""`, not an error. |
| `Rest`, `Grid<char>` | none | Remaining window, untrimmed |
| `~` / `AoCParser.SoftWs` | optional horizontal space | Always succeeds. There is no Layer-1 `IParse<Unit>`. |
| Template literal | none | Exact, including whitespace as written |

### `[Fmt]` field windows

A collection **field** in a mixed `[Fmt]` must have an explicit `:spec` — the
Layer-1 ladder is not used to guess that field's separator. The **element**
type may still be Layer 1: `{updates:line}` as `List<List<int>>` splits
lines explicitly, then each line is `List<int>` (comma vs hws).

A single-field record whose only field is a collection may omit `[Fmt]` —
that is Layer 1 on the whole fragment.

Bounded leaves parse in place. They are **not** sliced to the next literal
(`{from}-{to}` is `int`, then `-`, then `int`). A type is bounded when it is
`[SelfDelimited]` — numeric leaves, `char`, `Digits`, `Bits`, `Dir`, `Pos`.
Presence of `IParse<T>` is not enough: `bool`, `Word`, word-matching enums, and
wrappers over `Word` isolate to the next literal (`{flag},{n}`, `{color},{n}`).
Derivation **warns** (`AOC005`) for known adjacent numeric pairs. `{dir}{count}`
is allowed without a warning. Custom leaves that truly stop on their own opt in
with `[SelfDelimited]` plus `SelfDelimited.Register<T>()`.

Unbounded text (`Word`, `Rest`, `Line`, `bool`, `Grid`) and collection
fields still run until the next **non-empty** literal (`{parent}){child}`,
`{maze}\n\n{path:glued}`). The next template item after an unbounded field must
be that literal. `~` or another field is not a boundary (`AOC009`). An empty
stop (`TakeUntilWindow("")`, `{xs:''}`, `Sep.Exact("")`) is an error — use
`:glued` for no separator.

`:hws` splits on spaces/tabs only, not newlines. Wrapped number lists need
`:line` (or Layer 1 on the whole fragment).

## Layer 1 — type-driven

```csharp
input.Parse<List<int>>();                 // "12\n14\n1969" or "1,9,10,3"
input.Parse<List<(int, int)>>();          // "3   4\n1  2"
input.Parse<List<Dir>>();                 // "^>v<"
input.Parse<Grid<char>>();
```

Separator ladder for `List<T>` / `T[]` / `HashSet<T>`:

```text
blocks  ≻  line  ≻  ","  ≻  hws  ≻  glued
```

A trailing newline (AoC files always have one) is ignored when choosing the
separator, so `"1,2,3\n"` stays comma-separated. The comma step trims optional
spaces/tabs around each chunk, including the start and end of the collection,
so `"1, 2, 3"` and `"  1,2,3  "` still work at Layer 1. Inside `[Fmt]`,
`{vals:,}` is strict — write `{vals:comma}` for the same padded CSV as Layer 1,
or `{vals:', '}` when the comma must be followed by exactly one space.

Packed input with no whitespace (`^>v<`) falls through to `glued`. Leftover
non-element characters after a glued Layer-1 list are an error (`"^>v<x"`).

`AoCParser.ExplainSeparator(input)` prints the selected separator and which
ladder candidates appear in the fragment. If an element fails after an
automatic choice, the error names the separator and hints at
`List<List<int>>` / `List<(int, int)>` / `.SepBy`.

C# extras for forcing a separator as a type: `Lines<T>`, `Blocks<T>`, `Sep<T>`.

Use **Layer 1** when the whole file is one homogeneous collection.
Use **`[Fmt]`** as soon as the line has mixed literals or more than one collection.
Use **combinators** when you want a fixed separator and no guessing.

## Layer 2 — `[Fmt]`

```csharp
[Fmt("{from}-{to}")]
public sealed record IdRange(long From, long To);
```

| Token | Meaning |
|------|---------|
| `{name}` | field; a collection needs `:spec` |
| `{name:spec}` | collection field with `Sep` |
| `~` | optional horizontal whitespace |
| `~~` | literal `~` |
| `{{` / `}}` | literal braces |

A field name may appear once (case-insensitive: `{id}` → `Id`). Products with more than one field need `[Fmt]`.
A single-field record may omit it (`{name}` is implied).

### Multiline templates

```csharp
[Fmt("""
    Button A: X+{ax}, Y+{ay}
    Button B: X+{bx}, Y+{by}
    Prize: X={px}, Y={py}
    """)]
public sealed record Machine(...);
```

Rules, applied when the template is compiled:

1. `\r\n` / `\r` in the template become `\n`.
2. `stripMargin` runs only when `[Fmt(..., Margin = true)]`. At least one line
   must then have optional whitespace followed by `|`. Without `Margin = true`,
   a leading `|` is a literal character of the template.
3. One leading newline and one trailing newline of the template are stripped,
   so the closing `"""` can sit on its own line.
4. Every remaining character is significant, including spaces.

### Separator spec

| Spec | Meaning | Empty chunks |
|---|---|---|
| `,` `;` `->` … | exact string | keep (`"1,,2"` is an error) |
| quoted `', '` `' -> '` `'\n'` | exact string, spaces kept | keep |
| `hws` | run of spaces / tabs | drop |
| `line` | newline, skip empty lines | drop |
| `blocks` | blank line, skip empty blocks | drop |
| `comma` | `,` with optional spaces/tabs around every chunk, including the collection edges | keep |
| `glued` | `Many` of the element; skip newlines between items | n/a |

`{field:}` (empty spec) is an error — write `:glued` for no separator.

```csharp
[Fmt("{dir}{count}")]
public sealed record Segment(Dir Dir, int Count);

[Fmt("{maze}\n\n{path:glued}")]
public sealed record Input(Grid<char> Maze, Dir[] Path);
```

`R8` is two glued scalar fields, not `:glued`. `:glued` is a collection of
one element type (`^>v<`, possibly wrapped across lines).

## Enums

Unit enums: `[Lit("…")]` is an exact prefix in declaration order. Otherwise the
member name matches case-insensitively. First-letter shortcuts (`"N"` → `North`)
are not used.

Abstract record hierarchies are tried in declaration order from the same cursor
mark (full rewind):

1. **Declaration order = try order.** Put the more specific case first.
2. A compile-time warning (`AOC007`) is issued when one case’s leading literal
   is a prefix of a later case.

```csharp
public enum Color { Red, Green, Blue }   // "red" / "Red" / "RED" — not "R"

public enum Cell
{
    [Lit("#")] Wall,
    [Lit(".")] Open,
}

public abstract record Cmd;

[Fmt("toggle x={x}, y={y}")]
public sealed record Toggle(int X, int Y) : Cmd;

[Fmt("turn on x={a}..{b}")]
public sealed record TurnOn(int A, int B) : Cmd;
```

Word directions (`forward` / `down` / `up`) are commands, not `Parse<Dir>`:

```csharp
[Fmt("forward {n}")] public sealed record Forward(int N) : Cmd;
[Fmt("down {n}")]    public sealed record Down(int N) : Cmd;
[Fmt("up {n}")]      public sealed record Up(int N) : Cmd;
```

## Layer 3 — combinators

Everyday combinators: `SepBy` / `Lines` / `Blocks` / `Glued` / `.Words` /
`.Csv` / `.Opt` / `Either` / `.Attempt` / `.Cut`, `FlatMap` / `Zip` /
`ThenKeep` / `KeepThen` / `Between`, plus `AoCParser.Ints`, `AoCParser.Longs`,
`AoCParser.Extract`, `AoCParser.Regex`, `From` / `Whole` / `Total`, `Lit`.
`Many` is the strict repeater (no skip between items); packed directions with
line wraps use `:glued` / `.Glued()`, not `Int.Many()`. `.Words()` is `Sep.Hws`
(not the `Word` token). `.Csv()` is `Sep.Comma`.

The typed `.SepBy(Sep)` form is the main API. The `string` overload matches
`[Fmt]` (`","`, `"hws"`, `"line"`). A bare unknown name is **exact**, not a
spec error (`SepBy("lin")` splits on the letters `lin`). Only the rejected
aliases (`nl` / `ws` / `lines` / `blank`) and an empty spec fail in
`Sep.TryParseSpec`.

```csharp
AoCParser.Int.SepBy(", ").Parse("1, 2, 3");
AoCParser.Int.SepBy("hws").Parse("1  2");
AoCParser.Extract(new Regex(@"-?\d+"), AoCParser.Int).Parse("x=-3 y=10");
```

`AoCParser.Total` is the escape hatch for a true whole-fragment function.

`.Opt` is Layer 3 only. There is no `IParse<T?>` given automatically
(`Of<int?>()` still wraps `Opt` as a C# convenience for nullable value types).

## Layer 4 — domain types

- `Dir` — one character `N/U/^`, `S/D/v`, `E/R/>`, `W/L/<` at the current
  position (no leading skip). Put the space in the template: `"{dir} {dist}"`.
- `Pos` — `"3,4"`, `"3 4"`, `"3;4"`, `"(3,4)"`
- `Grid<char>` — remaining window as a rectangle; ragged rows are a `ParseError`

Packed direction paths:

```csharp
[Fmt("{path:glued}")]
public sealed record Input(List<Dir> Path);

"^>v<".Parse<List<Dir>>();
```

## Tokens

| Type | Meaning |
|------|---------|
| `bool` | `true` / `false` (case-insensitive whole word, not self-delimited). An unknown word is a committed failure. Use `Bits` for `1`/`0`/`#`/`.`. |
| `Word` | `\S+` from the current character |
| `Line` | one physical line, interior spaces kept |
| `Rest` | remaining fragment |
| `Digits` | `"987"` → `List<int>` of 9,8,7 |
| `Bits` | `.#` / `10` → `List<bool>` |
