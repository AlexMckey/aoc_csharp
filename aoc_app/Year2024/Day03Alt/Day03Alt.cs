using System.Text.RegularExpressions;
using McKeyLib.AocParse;
using McKeyLib.Puzzle;
using McKeyLib.Puzzle.Runner;

namespace AocApp.Year2024.Day03Alt;

using Data = List<Day03Alt.Tok>;

/// <summary>2024 Day 3 — Mull It Over.</summary>
public sealed class Day03Alt() : DayOf2024<Data>(3, "Mull It Over", "Alt")
{
    private static readonly Regex Pattern = new(@"mul\((?<x>\d{1,3}),(?<y>\d{1,3})\)|do(?:n't)?\(\)", RegexOptions.Compiled);

// Токены
    public abstract record Tok;
    sealed record Mul(int X, int Y) : Tok;
    sealed record Do : Tok;
    sealed record Dont : Tok;

    static Tok ToTok(string s) => s switch
    {
        "do()" => new Do(),
        "don't()" => new Dont(),
        _ => ParseMul(s),
    };

    static Mul ParseMul(string s)
    {
        var open = s.IndexOf('(');
        var comma = s.IndexOf(',');
        var close = s.IndexOf(')');
        return new Mul(int.Parse(s[(open + 1)..comma]), int.Parse(s[(comma + 1)..close]));
    }

    private long Calc(IEnumerable<Tok> toks, bool ignoreControl = false) =>
        toks.Aggregate((Acc: 0L, On: true), (acc, tok) => tok switch
        {
            Do when !ignoreControl => acc with { On = true },
            Dont when !ignoreControl => acc with { On = false },
            Mul(var x, var y) when acc.On || ignoreControl => acc with { Acc = acc.Acc + x * y },
            _ => acc
        }).Acc;
    
    public override Data Parse(string input) =>
        AoCParser.Extract(Pattern, AoCParser.Total(ToTok)).Run(input);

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
    public static void Main() => DayRunner.RunAndPrintDay(new Day03Alt());
}

// Year 2024 Day 03 Alt : Mull It Over
// === TEST: Sample ===
//  [V] Part 1: 161
//  [V] Part 2: 161
// === TEST: Sample with switch ===
//  [V] Part 1: 161
//  [V] Part 2: 48
// === Running on Real Data ===
// Year 2024 Day 03 Alt : Mull It Over
//      Load  : [  <1ms |   141KB ]
//      Parse : [  <1ms |   468KB ]
//  [V] Part 1: [  <1ms |    16KB ] -> 170778545
//  [V] Part 2: [  <1ms |    16KB ] -> 82868252
