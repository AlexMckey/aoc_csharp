using McKeyLib.AocParse;
using McKeyLib.Collections;
using McKeyLib.Puzzle;
using McKeyLib.Puzzle.Runner;

namespace AocApp.Year2024.Day01;

/// <summary>2024 Day 1 — Historian Hysteria.</summary>
public sealed class Day01() : DayOf2024<Day01.Data>(1, "Historian Hysteria")
{
    public readonly record struct Data(List<long> Left, List<long> Right);

    public override ExpectedResult Expected => new(1_151_792, 21_790_168);

    public override IReadOnlyList<SampleTest> Tests =>
    [
        new(
            "Official sample",
            """
            3   4
            4   3
            2   5
            1   3
            3   9
            3   3
            """,
            ExpectedPart1: 11,
            ExpectedPart2: 31)
    ];

    public override Data Parse(string input) =>
        input.Parse<List<(long, long)>>().Unzip().Create<Data>();

    public override Answer? Part1(Data data)
    {
        var left = data.Left.ToList();
        var right = data.Right.ToList();
        left.Sort();
        right.Sort();
        long sum = 0;
        for (var i = 0; i < left.Count; i++)
            sum += Math.Abs(left[i] - right[i]);
        return sum;
    }

    public override Answer? Part2(Data data)
    {
        var counts = data.Right.GroupBy(x => x).ToDictionary(g => g.Key, g => g.Count());
        long score = 0;
        foreach (var id in data.Left)
            score += id * counts.GetValueOrDefault(id, 0);
        return score;
    }

    /// <summary>IDE gutter ▶ — full day report (samples + real).</summary>
    public static void Main() => DayRunner.RunAndPrintDay(new Day01());
}

// Year 2024 Day 01 : Historian Hysteria
// === TEST: Official sample ===
//  [V] Part 1: 11
//  [V] Part 2: 31
// === Running on Real Data ===
// Year 2024 Day 01 : Historian Hysteria
//      Load  : [   2ms |   142KB ]
//      Parse : [   2ms |   596KB ]
//  [V] Part 1: [  <1ms |    24KB ] -> 1151792
//  [V] Part 2: [  <1ms |   139KB ] -> 21790168

