# Puzzle Module — AoC Solution Framework

Вывод: **Spectre.Console**. Ответ: **`Answer?`**. Parse: **`Day<TParsed>`**.

## Day template

```csharp
using McKeyLib.Puzzle;
using McKeyLib.Puzzle.Runner;

public sealed class Day01() : DayOf2024<Day01.Data>(1, "Historian Hysteria")
{
    public readonly record struct Data(/* ... */);

    public override ExpectedResult Expected => new(1_151_792, 21_790_168);
    // part2 unknown: new(1_151_792, Expect.Unknown)

    public override IReadOnlyList<SampleTest> Tests =>
    [
        new("Sample", """...""", 11, 31),
    ];

    public override Data Parse(string input) => ...;
    public override Answer? Part1(Data data) => ...;
    public override Answer? Part2(Data data) => null;

    // IDE gutter ▶ (Rider / VS) — this day only, full console report
    public static void Main() => DayRunner.RunAndPrintDay(new Day01());
}
```

> Имя должно быть **`Main`**, не `Run`: стрелка ▶ в C# IDE появляется у entry point.
> В проекте задан `StartupObject=AocApp.Program`, поэтому можно иметь `Main` в каждом дне + CLI.

## Semantics

| | Meaning |
|--|---------|
| `Answer?` **null** | unsolved (`[?]`) |
| `Answer` value | solved (`return 42` / `return "AB"`) |
| `Expect.Unknown` / default | expected not set — no fail on mismatch |
| known `Expect` | compare → `[V]` / `[X]` |

## Run

```text
dotnet run --project aoc_app -- 2024 1          # CLI (Program.Main)
# or click ▶ next to Day01.Main in the IDE
```

Report: **Load → Parse → Part 1 → Part 2**.

## Perf colors

Three bands (`Formatting.TimeColor` / `MemoryColor`):

| | green | yellow | red |
|--|-------|--------|-----|
| **time** | &lt; 5 ms | &lt; 30 ms | ≥ 30 ms |
| **mem delta** | &lt; 512 KB | &lt; 4 MB | ≥ 4 MB |
