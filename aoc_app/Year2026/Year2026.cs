using McKeyLib.Puzzle;
using McKeyLib.Puzzle.Runner;

namespace AocApp.Year2026;

/// <summary>Convenience base for days of 2024 with typed parse result.</summary>
public abstract class DayOf2026<TParsed>(int day, string title, string? alt = null)
    : Day<TParsed>(2026, day, title, alt);

/// <summary>Registry and year entrypoint for Advent of Code 2024.</summary>
public static class YearRegistry
{
    public static IReadOnlyList<Day> AllDays { get; } =
    [
        new Day00.Day00(),
        new Day01.Day01(),
        new Day02.Day02(),
        new Day03.Day03(),
        new Day04.Day04(),
        new Day05.Day05(),
        new Day06.Day06(),
        new Day07.Day07(),
        new Day08.Day08(),
        new Day09.Day09(),
        new Day10.Day10(),
        new Day11.Day11(),
        new Day12.Day12(),
    ];

    public static void Run() => YearRunner.Run(2026, AllDays);
}
