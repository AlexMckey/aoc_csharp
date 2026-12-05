using McKeyLib.AocParse;
using McKeyLib.Puzzle;
using McKeyLib.Puzzle.Runner;

namespace AocApp.Year2026.Day01;

using Data = List<int>;

public sealed class Day01() : DayOf2026<Data>(1, "Dusty Shed")
{
    public override Data Parse(string input) => input.Parse<Data>();

    public override Answer? Part1(Data data) => EdgeProduct(data, mostFrequent: true);

    public override Answer? Part2(Data data) => EdgeProduct(data, mostFrequent: false);

    /// <summary>Product of the three values with the highest or lowest frequency.</summary>
    private static long EdgeProduct(Data data, bool mostFrequent)
    {
        var byCount = data
            .GroupBy(n => n)
            .Select(g => (Value: g.Key, Count: g.Count()))
            .OrderBy(g => g.Count);
        var edge = mostFrequent ? byCount.TakeLast(3) : byCount.Take(3);
        return edge.Aggregate(1L, (acc, g) => acc * g.Value);
    }
    
    public override IReadOnlyList<SampleTest> Tests =>
    [
        new(
            "Simple sample",
            "57\n57\n55\n57\n76\n78\n57\n45\n43\n78\n43\n76\n43\n78\n57\n45\n57\n76\n43\n43\n76",
            ExpectedPart1: 186276,
            ExpectedPart2: 193050)
    ];
    
    public override ExpectedResult Expected => new(145344468, 11290448);
    
    /// <summary>IDE gutter ▶ — full day report (samples + real).</summary>
    public static void Main() => DayRunner.RunAndPrintDay(new Day01());
}

// Year 2026 Day 01 : Dusty Shed
// === TEST: Simple sample ===
// [V] Part 1: 186276
// [V] Part 2: 193050
// === Running on Real Data ===
// Year 2026 Day 01 : Dusty Shed
//     Load  : [   2ms |    74KB ]
//     Parse : [   8ms |   656KB ]
// [V] Part 1: [   1ms |   137KB ] -> 145344468
// [V] Part 2: [  <1ms |   136KB ] -> 11290448

