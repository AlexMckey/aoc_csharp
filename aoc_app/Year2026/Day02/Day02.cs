using System.Numerics;
using McKeyLib.AocParse;
using McKeyLib.Puzzle;
using McKeyLib.Puzzle.Runner;

namespace AocApp.Year2026.Day02;

using Data = List<char>;

public sealed class Day02() : DayOf2026<Data>(2, "Fulminating Farmland")
{
    public override Data Parse(string input) => input.Parse<Data>();

    private const string Colors = "roygbv";
    private readonly int _len = Colors.Length;
    private readonly string _ring = Colors + Colors[0];

    private int Jump(char ch) => _ring.IndexOf(ch, 1);

    private int Forward(int from, int to)
    {
        var delta = to - from;
        return delta > 0 ? delta : delta + _len;
    }

    private int CalcDistance(Data data) =>
        data.Select(Jump).Aggregate(new { sum = 0, from = 0 },
            (acc, next) =>
                new { sum = acc.sum + Forward(acc.from, next), from = next }).sum;
    
    public override Answer? Part1(Data data) => CalcDistance(data);

    public override Answer? Part2(Data data) => 
        Jump(data.MinBy(Jump)) + (data.Count - 1) * _len;
    
    public override IReadOnlyList<SampleTest> Tests =>
    [
        new("Sample1", "obbvb", ExpectedPart1: 16),
        new("Sample2", "roygbv", ExpectedPart1: 11),
        new("Sample3", "vbgyor", ExpectedPart1: 30),
        new("Sample4", "vvvvvv", ExpectedPart1: 35),
        new("Sample5", "rybryb", ExpectedPart2: 32),
        new("Sample6", "groovyyoyo", ExpectedPart2: 55),
        new("Sample7", "roygbvroygbvroygbv", ExpectedPart2: 103),
    ];
    
    public override ExpectedResult Expected => new(3937, 6397);
    
    /// <summary>IDE gutter ▶ — full day report (samples + real).</summary>
    public static void Main() => DayRunner.RunAndPrintDay(new Day02());
}

//Year 2026 Day 02 : Fulminating Farmland
//=== TEST: Sample1 ===
// [V] Part 1: 16
// [V] Part 2: 25
//=== TEST: Sample2 ===
// [V] Part 1: 11
// [V] Part 2: 31
//=== TEST: Sample3 ===
// [V] Part 1: 30
// [V] Part 2: 31
//=== TEST: Sample4 ===
// [V] Part 1: 35
// [V] Part 2: 35
//=== TEST: Sample5 ===
// [V] Part 1: 16
// [V] Part 2: 32
//=== TEST: Sample6 ===
// [V] Part 1: 37
// [V] Part 2: 55
//=== TEST: Sample7 ===
// [V] Part 1: 23
// [V] Part 2: 103
//=== Running on Real Data ===
// Year 2026 Day 02 : Fulminating Farmland
//      Load  : [   4ms |    34KB ]
//      Parse : [  <1ms |    56KB ]
//  [V] Part 1: [  <1ms |    40KB ] -> 3937
//  [V] Part 2: [  <1ms |    16KB ] -> 6397

