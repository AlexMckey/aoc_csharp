using McKeyLib.Algo;
using McKeyLib.AocParse;
using McKeyLib.Geometry;
using McKeyLib.Puzzle;
using McKeyLib.Puzzle.Runner;

namespace AocApp.Year2026.Day07;

using Data = List<Location>;

public abstract record Location;

[Fmt("{l} is at {p}")]
public sealed record At(Word L, Pos P) : Location;

[Fmt("{l} is {d} from {from}")]
public sealed record Offset(Word L, Pos D, Word From) : Location;

[Fmt("{l} is between {a} and {b}")]
public sealed record Between(Word L, Word A, Word B) : Location;

public sealed class Day07() : DayOf2026<Data>(7, "Lava Flows", "sparse")
{
    public override Data Parse(string input) => input.Parse<Data>();

    public override Answer? Part1(Data data) => AnswerOf(Locate(data, "SHOVEL"));

    public override Answer? Part2(Data data) => AnswerOf(Locate(data, "X"));

    public override IReadOnlyList<SampleTest> Tests =>
    [
        new(
            "Test1",
            "A is at 10606,13707\nB is +17,-161 from A\nC is -91,+60 from D\nE is at 10379,13888\nG is +0,-0 from H\nSHOVEL is between F and C\nF is at 9960,13817\nD is between E and B",
            ExpectedPart1: "10185,13797"),
    ];

    public override ExpectedResult Expected => new("10364,15127", "17387,11625");

    /// <summary>IDE gutter ▶ — full day report (samples + real).</summary>
    public static void Main() => DayRunner.RunAndPrintDay(new Day07());

    private static Answer? AnswerOf(string? value)
    {
        if (value is null)
            return null;
        return new Answer(value);
    }

    private static string? Locate(Data locations, string name)
    {
        if (!Mentions(locations, name))
            return null;

        var x = Coordinate(locations, name, p => p.X);
        var y = Coordinate(locations, name, p => p.Y);
        return x is int xv && y is int yv ? $"{xv},{yv}" : null;
    }

    private static bool Mentions(Data locations, string name) =>
        locations.Any(location => location switch
        {
            At(var l, _) => l.Value == name,
            Offset(var l, _, var from) => l.Value == name || from.Value == name,
            Between(var l, var a, var b) => l.Value == name || a.Value == name || b.Value == name,
            _ => false,
        });

    private static int? Coordinate(Data locations, string name, Func<Pos, int> coord)
    {
        var equations = locations.Select(location => location switch
        {
            At(var l, var p) => SparseGaussian.Equation<string>.Of(coord(p), (l.Value, 1)),
            Offset(var l, var d, var from) =>
                SparseGaussian.Equation<string>.Of(coord(d), (l.Value, 1), (from.Value, -1)),
            Between(var l, var a, var b) =>
                SparseGaussian.Equation<string>.Of(0, (l.Value, 2), (a.Value, -1), (b.Value, -1)),
            _ => throw new ArgumentOutOfRangeException(nameof(location)),
        });

        if (SparseGaussian.Solve(equations)?.Fixed(name) is not Rational value)
            return null;
        return value.AsInt();
    }
}

//Year 2026 Day 07 sparse : Lava Flows
// === TEST: Test1 ===
//     [V] Part 1: 10185,13797
//     [?] Part 2: unsolved
// === Running on Real Data ===
// Year 2026 Day 07 sparse : Lava Flows
//     Load  : [   1ms |   162KB ]
//     Parse : [   3ms |  2.43MB ]
// [V] Part 1: [ 416ms |  1.27MB ] -> 10364,15127
// [V] Part 2: [ 261ms |  4.45MB ] -> 17387,11625
