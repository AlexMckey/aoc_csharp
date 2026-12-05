# AGENTS.md

Advent of Code solutions in C#. Shared framework lives in `mckey-lib`; puzzle days live under `aoc_app/Year{YYYY}/`.

## Build & Run

```
dotnet build
dotnet run --project aoc_app              # year summary (default year)
dotnet run --project aoc_app -- 2024 1    # one day (full report)
dotnet run --project aoc_app -- 2024      # year summary table
```

### Run a day from IDE

1. Startup project: **`aoc_app`**
2. Launch profile e.g. `2024 Day 01` (`aoc_app/Properties/launchSettings.json`)
3. **F5** / Run — full Spectre console report

## Stack

- **.NET 11** (`net11.0`)
- **Spectre.Console** — day/year output
- Solution: `aoc.slnx`
- Projects: `mckey-lib`, `mckey-lib.AoCParser.Gen`, `aoc_app`

## Project Layout

```
aoc.slnx
mckey-lib/
  AoCParser/               # type-driven + [Fmt] + combinators
  Parse/                   # A+/B/C fragment parsers (see Parse/README.md)
  Parser/                  # type-first façade over Parse
  Puzzle/
    Core/                  # Day, Result, Status
    Loader/                # FileLoader, AoCConfig
    Util/                  # Measurement, Formatting
    Output/                # OutputFormatter (Spectre)
    Runner/                # DayRunner, YearRunner
mckey-lib.AoCParser.Gen/   # compile-time [Fmt] field-name check
mckey-lib.Tests/
aoc_app/
  Program.cs
  Properties/launchSettings.json
  Year{YYYY}/
    Year{YYYY}.cs
    Day{NN}/Day{NN}.cs
```

## Adding a New Day

1. Create `aoc_app/Year{YYYY}/Day{NN}/Day{NN}.cs`
2. Namespace: `AocApp.Year{YYYY}`
3. `public sealed class Day{NN}() : DayOf{YYYY}<TParsed>(NN, "Title")`
4. Override `Parse`, `Part1`, `Part2`, optionally `Expected` / `Tests`
   - Prefer `McKeyLib.AocParse` / `AoCParser`: `input.Parse<T>()` / `[Fmt("Card ~{id}: {win:hws} | {you:hws}")]`. Named specs: `:hws`, `:line`, `:blocks`, `:glued`, `:comma`.
   - Old `McKeyLib.Parse` / `Parser` remain for existing days
5. Optional IDE entry: `public static void Main() => DayRunner.RunAndPrintDay(new Day{NN}());`
6. Register in `YearRegistry.AllDays`
7. `dotnet run --project aoc_app -- {YYYY} {NN}` (or ▶ next to day's `Main`)

### Day template

```csharp
using McKeyLib.Puzzle;
using McKeyLib.Puzzle.Runner;

namespace AocApp.Year2024;

public sealed class DayNN() : DayOf2024<DayNN.Data>(NN, "Title")
{
    public readonly record struct Data(/* ... */);

    public override ExpectedResult Expected => new(0, Expect.Unknown);

    public override IReadOnlyList<SampleTest> Tests =>
    [
        new("Sample", """
            sample input
            """, ExpectedPart1: 0)
    ];

    public override Data Parse(string input) => default;

    public override Answer? Part1(Data data) => null;
    public override Answer? Part2(Data data) => null;

    // IDE gutter ▶ — must be named Main (not Run)
    public static void Main() => DayRunner.RunAndPrintDay(new DayNN());
}
```

## Input files

- **Windows:** `d:\YandexDisk\Devs\AoC\AoCInput\{year}\day{NN}.txt`
- **Linux/macOS:** `~/Devs/AoC/AoCInput/{year}/day{NN}.txt`

## Notes for agents

- Prefer `Day` + `DayRunner` / `YearRunner` from `McKeyLib.Puzzle`.
- Output is Spectre only (`OutputFormatter`).
- Do not put parsing helpers on `Day`; add them under `mckey-lib` as needed.
- Keep solutions self-contained per day file; register in the year list.
