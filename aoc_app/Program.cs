using McKeyLib.Puzzle;
using McKeyLib.Puzzle.Runner;
using Year2024Registry = AocApp.Year2024.YearRegistry;
using Year2026Registry = AocApp.Year2026.YearRegistry;

namespace AocApp;

/// <summary>
/// Advent of Code (C#) entrypoint — full console report.
/// <code>
/// // IDE: startup project aoc_app, pick launch profile (e.g. "2024 Day 01"), F5
///
/// // CLI:
/// dotnet run --project aoc_app              # year summary (default year)
/// dotnet run --project aoc_app -- 2024
/// dotnet run --project aoc_app -- 1
/// dotnet run --project aoc_app -- 2024 1
/// </code>
/// </summary>
public static class Program
{
    private const int DefaultYear = 2024;

    private static IReadOnlyList<Day> AllDays() =>
    [
        ..Year2024Registry.AllDays,
        ..Year2026Registry.AllDays,
    ];

    public static int Main(string[] args)
    {
        if (args.Any(a => a is "-h" or "--help"))
        {
            PrintUsage();
            return 0;
        }

        try
        {
            return ParseArgs(args) switch
            {
                RunMode.AllYear y => RunYear(y.YearNumber),
                RunMode.OneDay d => RunDay(d.YearNumber, d.DayNumber),
                _ => 1,
            };
        }
        catch (Exception ex)
        {
            PrintUsage();
            Console.Error.WriteLine();
            Console.Error.WriteLine($"error: {ex.Message}");
            return 1;
        }
    }

    private static RunMode ParseArgs(string[] args) => args switch
    {
        [] => new RunMode.AllYear(DefaultYear),

        [var only] =>
            int.TryParse(only, out var n)
                ? IsYear(n) ? new RunMode.AllYear(n)
                    : IsDay(n) ? new RunMode.OneDay(DefaultYear, n)
                    : throw new ArgumentException($"expected year (2015..=2099) or day (1..=25), got {n}")
                : throw new ArgumentException($"invalid argument: {only}"),

        [var yearS, var dayS] when int.TryParse(yearS, out var year) && int.TryParse(dayS, out var day) =>
            !IsYear(year) ? throw new ArgumentException($"invalid year {year}")
            : !IsDay(day) ? throw new ArgumentException($"invalid day {day}")
            : new RunMode.OneDay(year, day),

        _ => throw new ArgumentException($"too many arguments: [{string.Join(", ", args)}]"),
    };

    private static int RunYear(int year)
    {
        var days = AllDays().Where(d => d.Year == year).ToList();
        if (days.Count == 0)
        {
            Console.Error.WriteLine($"error: no solutions registered for year {year}");
            return 1;
        }

        YearRunner.Run(year, days);
        return 0;
    }

    private static int RunDay(int year, int day)
    {
        var matched = AllDays()
            .Where(d => d.Year == year && d.DayNumber == day)
            .ToList();

        if (matched.Count == 0)
        {
            Console.Error.WriteLine($"error: no solution registered for {year} day {day:D2}");
            var available = AllDays()
                .Where(d => d.Year == year)
                .Select(d => d.Alt is null ? $"{d.DayNumber:D2}" : $"{d.DayNumber:D2}({d.Alt})")
                .ToList();
            if (available.Count == 0)
                Console.Error.WriteLine($"no days registered for {year}");
            else
                Console.Error.WriteLine($"registered days: {string.Join(", ", available)}");
            return 1;
        }

        var runner = DayRunner.Default;
        foreach (var sol in matched)
        {
            runner.RunAndPrint(sol);
            Console.WriteLine();
        }

        return 0;
    }

    private static bool IsYear(int n) => n is >= 2015 and <= 2099;
    private static bool IsDay(int n) => n is >= 1 and <= 25;

    private static void PrintUsage()
    {
        var years = AllDays().Select(d => d.Year).Distinct().OrderBy(y => y).ToList();
        var yearsStr = years.Count == 0 ? "(none)" : string.Join(", ", years);
        Console.WriteLine(
            $"""
            Advent of Code (C#)

            IDE:
              Startup project: aoc_app
              Pick a launch profile (e.g. "2024 Day 01") and Run / F5
              Profiles: aoc_app/Properties/launchSettings.json

            CLI:
              dotnet run --project aoc_app              # year {DefaultYear} summary
              dotnet run --project aoc_app -- <year>
              dotnet run --project aoc_app -- <day>
              dotnet run --project aoc_app -- <year> <day>
              dotnet run --project aoc_app -- --help

            Examples:
              dotnet run --project aoc_app -- 2024 1    # day 1 of 2024
              dotnet run --project aoc_app -- 2024      # year summary

            Registered years: {yearsStr}
            Default year: {DefaultYear}
            """);
    }

    private abstract record RunMode
    {
        public sealed record AllYear(int YearNumber) : RunMode;
        public sealed record OneDay(int YearNumber, int DayNumber) : RunMode;
    }
}
