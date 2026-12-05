using McKeyLib.Puzzle.Util;
using Spectre.Console;

namespace McKeyLib.Puzzle.Output;

/// <summary>Day/year reports via Spectre.Console (tables + markup).</summary>
public static class OutputFormatter
{
    private const int TimeFieldWidth = 6;
    private const int MemFieldWidth = 8;

    public static void PrintYearSummary(int year, IReadOnlyList<RunResult> results)
    {
        var totalSolutions = results.Count;
        var totalTests = results.Sum(r => r.TestResults.Count * 2);
        var passedTests = results.Sum(run =>
            run.TestResults.Sum(test =>
                (test.Part1.Status == Status.Verified ? 1 : 0) +
                (test.Part2.Status == Status.Verified ? 1 : 0)));

        var allTestsPassed = results.All(run =>
            run.TestResults.All(test =>
                test.Part1.Status != Status.Failed && test.Part2.Status != Status.Failed));

        AnsiConsole.WriteLine();
        AnsiConsole.MarkupLine($"[cyan bold]*** Advent of Code {year} - Tests summary ***[/]");
        AnsiConsole.MarkupLine($"[white]Solutions :[/] [blue bold]{totalSolutions}[/]");
        AnsiConsole.MarkupLine($"[white]Tests     :[/] [blue bold]{passedTests}/{totalTests} passed[/]");
        AnsiConsole.MarkupLine(allTestsPassed
            ? "[white]Status    :[/] [green bold][[V]] All tests passed[/]"
            : "[white]Status    :[/] [red bold][[X]] Some tests failed[/]");

        AnsiConsole.WriteLine();
        AnsiConsole.Write(new Rule().RuleStyle("grey"));
        AnsiConsole.WriteLine();
        AnsiConsole.MarkupLine($"[cyan bold]*** Advent of Code {year} - Real data runs ***[/]");
        AnsiConsole.WriteLine();

        var table = new Table()
            .Border(TableBorder.Rounded)
            .AddColumn(new TableColumn("Day").Centered())
            .AddColumn(new TableColumn("Alt").Centered())
            .AddColumn(new TableColumn("Title").LeftAligned())
            .AddColumn(new TableColumn("Correct").Centered())
            .AddColumn(new TableColumn("Total Time").Centered())
            .AddColumn(new TableColumn("Memory Used").Centered())
            .AddColumn(new TableColumn("Part1 Result").Centered())
            .AddColumn(new TableColumn("Part2 Result").Centered());

        foreach (var result in results)
        {
            var day = result.Day;
            var allCorrect = result.RealResults.All(p => p.Status == Status.Verified);
            var totalTime = result.LoadMeasurement.TimeMs
                + result.ParseMeasurement.TimeMs
                + result.RealResults.Sum(p => p.TimeMs);
            var totalMemory = result.LoadMeasurement.MemoryMb
                + result.ParseMeasurement.MemoryMb
                + result.RealResults.Sum(p => p.MemoryMb);
            var part1 = result.RealResults.ElementAtOrDefault(0);
            var part2 = result.RealResults.ElementAtOrDefault(1);

            var correct = allCorrect ? "[green bold][[V]][/]" : "[red bold][[X]][/]";
            var time = Colored(Formatting.FormatTime(totalTime), Formatting.TimeColor(totalTime));
            var mem = Colored(Formatting.FormatMemory(totalMemory), Formatting.MemoryColor(totalMemory));
            var p1 = part1?.Result is { } a1
                ? $"[green bold]{Markup.Escape(a1.ToString())}[/]"
                : "";
            var p2 = part2?.Result is { } a2
                ? $"[green bold]{Markup.Escape(a2.ToString())}[/]"
                : "";

            table.AddRow(
                day.DayNumber.ToString("D2"),
                Markup.Escape(day.Alt ?? ""),
                Markup.Escape(day.Title),
                correct,
                time,
                mem,
                p1,
                p2);
        }

        AnsiConsole.Write(table);
    }

    public static void PrintDayResult(RunResult result)
    {
        WriteDayHeader(result.Day);

        if (result.TestResults.Count > 0)
        {
            foreach (var testResult in result.TestResults)
            {
                AnsiConsole.MarkupLine(
                    $"=== TEST: [rgb(160,82,45) bold]{Markup.Escape(testResult.Test.Name)}[/] ===");
                PrintTestPart(testResult.Part1);
                PrintTestPart(testResult.Part2);
            }
        }

        if (result.LoadError is not null)
        {
            AnsiConsole.MarkupLine("=== Running on Real Data ===");
            AnsiConsole.MarkupLine($"        [red bold]error: {Markup.Escape(result.LoadError)}[/]");
            return;
        }

        AnsiConsole.MarkupLine("=== Running on Real Data ===");
        WriteDayHeader(result.Day);

        AnsiConsole.MarkupLine(
            $"     [purple]Load  :[/] {PerfBlock(result.LoadMeasurement.TimeMs, result.LoadMeasurement.MemoryMb)}");

        if (result.ParseError is not null)
        {
            AnsiConsole.MarkupLine(
                $"     [purple]Parse :[/] {PerfBlock(result.ParseMeasurement.TimeMs, result.ParseMeasurement.MemoryMb)}");
            AnsiConsole.MarkupLine($"        [red bold]error: {Markup.Escape(result.ParseError)}[/]");
            return;
        }

        AnsiConsole.MarkupLine(
            $"     [purple]Parse :[/] {PerfBlock(result.ParseMeasurement.TimeMs, result.ParseMeasurement.MemoryMb)}");

        foreach (var partResult in result.RealResults)
            PrintRealPart(partResult);
    }

    private static void WriteDayHeader(Day day)
    {
        // Brown for alt label (saddle brown); yellow for puzzle title
        var alt = day.Alt is not null
            ? $" [orchid1 bold]{Markup.Escape(day.Alt)}[/]"
            : "";
        AnsiConsole.MarkupLine(
            $"[cyan]Year[/] [blue bold]{day.Year}[/] " +
            $"[cyan]Day[/] [blue bold]{day.DayNumber:D2}[/]{alt} " +
            $"[cyan]:[/] [yellow bold]{Markup.Escape(day.Title)}[/]");
    }

    private static void PrintTestPart(PartResult part)
    {
        var mark = StatusMark(part.Status);
        var resultStr = part.Result is { } answer
            ? $"[blue bold]{Markup.Escape(answer.ToString())}[/]"
            : "[grey bold]unsolved[/]";
        AnsiConsole.MarkupLine($" {mark} [purple]Part {part.Part}:[/] {resultStr}");
        PrintPartDiagnostics(part);
    }

    private static void PrintRealPart(PartResult part)
    {
        var mark = StatusMark(part.Status);
        var perf = PerfBlock(part.TimeMs, part.MemoryMb);
        var resultStr = part.Result is { } answer
            ? $"[green bold]{Markup.Escape(answer.ToString())}[/]"
            : "[grey bold]unsolved[/]";
        AnsiConsole.MarkupLine($" {mark} [purple]Part {part.Part}:[/] {perf} -> {resultStr}");
        PrintPartDiagnostics(part);
    }

    private static void PrintPartDiagnostics(PartResult part)
    {
        if (part.Status == Status.Failed && part.Expected.IsKnown)
            AnsiConsole.MarkupLine(
                $"        [yellow bold]expected: {Markup.Escape(part.Expected.Value.ToString())}[/]");

        if (part.Status == Status.Error && part.Error is not null)
            AnsiConsole.MarkupLine($"        [red bold]error: {Markup.Escape(ErrorMessage(part.Error))}[/]");
    }

    private static string StatusMark(Status status) => status switch
    {
        Status.Verified => "[green bold][[V]][/]",
        Status.Failed => "[red bold][[X]][/]",
        Status.Unsolved => "[grey bold][[?]][/]",
        Status.Error => "[red bold][[!]][/]",
        _ => "[grey bold][[?]][/]",
    };

    private static string PerfBlock(long timeMs, double memoryMb)
    {
        var timePlain = Formatting.FormatTime(timeMs).PadLeft(TimeFieldWidth);
        var memPlain = Formatting.FormatMemory(memoryMb).PadLeft(MemFieldWidth);
        var time = Colored(timePlain, Formatting.TimeColor(timeMs));
        var mem = Colored(memPlain, Formatting.MemoryColor(memoryMb));
        return $"[white][[[/]{time}[white] |[/]{mem}[white] ]][/]";
    }

    private static string Colored(string text, string color) =>
        $"[{color} bold]{Markup.Escape(text)}[/]";

    private static string ErrorMessage(SolError error) => error switch
    {
        SolError.Timeout t => $"Timeout after {t.Ms}ms",
        SolError.RuntimeError r => r.Exception.Message,
        _ => "Unknown error",
    };
}
