using McKeyLib.AocParse;
using McKeyLib.Puzzle;
using McKeyLib.Puzzle.Runner;

namespace AocApp.Year2026.Day00;

using Data = List<int>;
public sealed class Day00() : DayOf2026<Data>(0, "Simple Sample")
{
    public override Data Parse(string input) => input.Parse<Data>();

    public override Answer? Part1(Data data) => data.Sum();

    public override Answer? Part2(Data data) => data.Aggregate(1L, (acc, cur) => acc * cur);
    
    public override IReadOnlyList<SampleTest> Tests =>
    [
        new(
            "Simple sample",
            "1,2,3,4,5,6,7,8,9",
            ExpectedPart1: 45,
            ExpectedPart2: 362_880)
    ];
    
    public override ExpectedResult Expected => new(120, 20_118_067_200L);
    
    /// <summary>IDE gutter ▶ — full day report (samples + real).</summary>
    public static void Main() => DayRunner.RunAndPrintDay(new Day00());
}