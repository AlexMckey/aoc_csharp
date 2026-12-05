using McKeyLib.AocParse;
using McKeyLib.Grid;
using McKeyLib.Puzzle;
using McKeyLib.Puzzle.Runner;

namespace AocApp.Year2024.Day06;

public sealed class Day06() : DayOf2024<Grid<char>>(6, "Guard Gallivant")
{
    public override Grid<char> Parse(string input) => input.Parse<Grid<char>>();

    public override Answer? Part1(Grid<char> data)
    {
        return null;
    }

    public override Answer? Part2(Grid<char> data)
    {
        return data.Render();
    }
    public override ExpectedResult Expected => new(4580, 1480);

    public override IReadOnlyList<SampleTest> Tests =>
    [
        new(
            "Official sample",
            """
            ....#.....
            .........#
            ..........
            ..#.......
            .......#..
            ..........
            .#..^.....
            ........#.
            #.........
            ......#...
            """,
            ExpectedPart1: 41,
            ExpectedPart2: 6)
    ];
    
    /// <summary>IDE gutter ▶ — full day report (samples + real).</summary>
    public static void Main() => DayRunner.RunAndPrintDay(new Day06());
}