using McKeyLib.AocParse;
using McKeyLib.Collections;
using McKeyLib.Puzzle;
using McKeyLib.Puzzle.Runner;

namespace AocApp.Year2024.Day02;

using Report = IReadOnlyList<int>;
using Data = List<List<int>>;

public static class ReportListExtensions
{
    public static bool IsSafe(this Report report)
    {
        if (report.Count < 2) return true;
        var sign = Math.Sign(report[1] - report[0]);
        if (sign == 0) return false;
        return report.ZipWithNext((a, b) => b - a)
            .All(d => Math.Sign(d) == sign && Math.Abs(d) is >= 1 and <= 3);
    }
    
    public static bool IsSafeWithOneBad(this Report report) =>
        Enumerable.Range(0, report.Count)
            .Any(i => report.Where((_, j) => j != i).ToList().IsSafe());
}

/// <summary>2024 Day 2 — Red-Nosed Reports.</summary>
public sealed class Day02() : DayOf2024<Data>(2, "Red-Nosed Reports")
{
    public override Data Parse(string input) => input.Parse<List<List<int>>>();
    
    public override Answer? Part1(Data data)
    {
        return data.Count(rep => rep.IsSafe());
    }

    public override Answer? Part2(Data data)
    {
        return data.Count(rep => rep.IsSafeWithOneBad());
    }
    
    public override ExpectedResult Expected => new(432, 488);

    public override IReadOnlyList<SampleTest> Tests =>
    [
        new(
            "Official sample",
            """
            7 6 4 2 1
            1 2 7 8 9
            9 7 6 2 1
            1 3 2 4 5
            8 6 4 4 1
            1 3 6 7 9
            """,
            ExpectedPart1: 2,
            ExpectedPart2: 4)
    ];
    
    /// <summary>IDE gutter ▶ — full day report (samples + real).</summary>
    public static void Main() => DayRunner.RunAndPrintDay(new Day02());
}

// Year 2024 Day 02 : Red-Nosed Reports
// === TEST: Official sample ===
//  [V] Part 1: 2
//  [V] Part 2: 4
// === Running on Real Data ===
// Year 2024 Day 02 : Red-Nosed Reports
//      Load  : [  10ms |   148KB ]
//      Parse : [   3ms |  1.38MB ]
//  [V] Part 1: [  <1ms |   185KB ] -> 432
//  [V] Part 2: [   3ms |  2.00MB ] -> 488
