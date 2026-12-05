using System.Text.RegularExpressions;
using McKeyLib.AocParse;
using McKeyLib.Puzzle;
using McKeyLib.Puzzle.Runner;

namespace AocApp.Year2024.Day03;

using Data = Rest;

/// <summary>2024 Day 3 — Mull It Over.</summary>
public sealed class Day03() : DayOf2024<Data>(3, "Mull It Over")
{

    private static readonly Regex R = new(
        @"mul\((?<x>\d{1,3}),(?<y>\d{1,3})\)|do(?:n't)?\(\)",
        RegexOptions.Compiled);

    private long Calc(string str, bool ignoreControl = false) =>
        R.Matches(str)
            .Aggregate(
                (Acc: 0L, On: true),
                (t, m) => m switch
                {
                    { Value: "do()" } when !ignoreControl
                        => t with { On = true },
                    { Value: "don't()" } when !ignoreControl
                        => t with { On = false },
                    _ when m.Groups["x"].Success && (t.On || ignoreControl)
                        => t with
                        {
                            Acc = t.Acc
                                  + long.Parse(m.Groups["x"].Value)
                                  * long.Parse(m.Groups["y"].Value)
                        },
                    _ => t
                })
            .Acc;

    public override Data Parse(string input) => input.Parse<Rest>();

    public override Answer? Part1(Data data) => Calc(data, ignoreControl: true);

    public override Answer? Part2(Data data) => Calc(data);
    
    public override ExpectedResult Expected => new(170_778_545, 82_868_252);

    public override IReadOnlyList<SampleTest> Tests =>
    [
        new(
            "Sample",
            """
            xmul(2,4)%&mul[3,7]!@^do_not_mul(5,5)+mul(32,64]then(mul(11,8)mul(8,5))
            """,
            ExpectedPart1: 161,
            ExpectedPart2: 161),
        new(
            "Sample with switch",
            """
            xmul(2,4)&mul[3,7]!^don't()_mul(5,5)+mul(32,64](mul(11,8)undo()?mul(8,5))
            """,
            ExpectedPart1: 161,
            ExpectedPart2: 48)
    ];
    
    /// <summary>IDE gutter ▶ — full day report (samples + real).</summary>
    public static void Main() => DayRunner.RunAndPrintDay(new Day03());
}

// Year 2024 Day 03 : Mull It Over
// === TEST: Sample ===
//  [V] Part 1: 161
//  [V] Part 2: 161
// === TEST: Sample with switch ===
//  [V] Part 1: 161
//  [V] Part 2: 48
// === Running on Real Data ===
// Year 2024 Day 03 : Mull It Over
//      Load  : [   1ms |   142KB ]
//      Parse : [  <1ms |     8KB ]
//  [V] Part 1: [  <1ms |   452KB ] -> 170778545
//  [V] Part 2: [  <1ms |   418KB ] -> 82868252
