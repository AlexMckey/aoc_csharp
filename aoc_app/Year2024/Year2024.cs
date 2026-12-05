using McKeyLib.Puzzle;
using McKeyLib.Puzzle.Runner;

namespace AocApp.Year2024;

/// <summary>Convenience base for days of 2024 with typed parse result.</summary>
public abstract class DayOf2024<TParsed>(int day, string title, string? alt = null)
    : Day<TParsed>(2024, day, title, alt);

/// <summary>Registry and year entrypoint for Advent of Code 2024.</summary>
public static class YearRegistry
{
    public static IReadOnlyList<Day> AllDays { get; } =
    [
        new Day01.Day01(),
        new Day02.Day02(),
        new Day03.Day03(),
        new Day03Alt.Day03Alt(),
        new Day04.Day04(),
        new Day05.Day05(),
        new Day05Alt.Day05Alt(),
        new Day06.Day06(),
    ];

    public static void Run() => YearRunner.Run(2024, AllDays);
}
