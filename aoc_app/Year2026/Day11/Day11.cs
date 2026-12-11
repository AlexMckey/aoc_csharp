using McKeyLib.AocParse;
using McKeyLib.Intervals;
using McKeyLib.Puzzle;
using McKeyLib.Puzzle.Runner;

namespace AocApp.Year2026.Day11;

using Data = List<Cmd>;

public abstract record Op;

[Fmt("acc + {value}")]
public sealed record Add(long Value) : Op;

[Fmt("{value} - acc")]
public sealed record Sub(long Value) : Op;

public abstract record Rel;

[Fmt("< {bound}")]
public sealed record Lt(long Bound) : Rel;

[Fmt("> {bound}")]
public sealed record Gt(long Bound) : Rel;

public abstract record Cmd;

[Fmt("acc = {op} if acc {rel}")]
public sealed record When(Op Op, Rel Rel) : Cmd;

[Fmt("acc = {op}")]
public sealed record Run(Op Op) : Cmd;

public sealed class Day11() : DayOf2026<Data>(11, "Sprawling Warehouse")
{
    private const long TargetId = 2026;

    public override Data Parse(string input) => input.Parse<Data>();

    public override Answer? Part1(Data program) => LocationId(program, TargetId);

    public override Answer? Part2(Data program) =>
        IdLocations(program, IntervalSet.Single(Interval.Point(TargetId))).Length;

    public override IReadOnlyList<SampleTest> Tests =>
    [
        new(
            "Test1",
            """
            acc = acc + 48 if acc < 460
            acc = 1538 - acc
            acc = 2109 - acc if acc > 1055
            acc = acc + 513
            acc = acc + -8 if acc > 1554
            acc = 3937 - acc
            acc = 4773 - acc if acc > 2385
            acc = acc + 1 if acc > 2380
            acc = 4765 - acc if acc < 2382
            acc = acc + -1 if acc < 2384
            acc = 4769 - acc if acc < 2385
            acc = acc + -359
            """,
            3545L,
            40),
    ];

    public override ExpectedResult Expected => new(114416610143L, 192157933204408L);

    /// <summary>IDE gutter ▶ — full day report (samples + real).</summary>
    public static void Main() => DayRunner.RunAndPrintDay(new Day11());

    private static long LocationId(List<Cmd> program, long id) =>
        program.Aggregate(id, Step);

    private static IntervalSet IdLocations(List<Cmd> program, IntervalSet loc)
    {
        for (var i = program.Count - 1; i >= 0; i--)
            loc = Preimage(program[i], loc);
        return loc;
    }

    private static long Step(long acc, Cmd cmd) => cmd switch
    {
        Run(var op) => Apply(acc, op),
        When(var op, var rel) => Holds(acc, rel) ? Apply(acc, op) : acc,
        _ => throw new ArgumentOutOfRangeException(nameof(cmd)),
    };

    private static long Apply(long acc, Op op) => op switch
    {
        Add(var value) => checked(acc + value),
        Sub(var value) => checked(value - acc),
        _ => throw new ArgumentOutOfRangeException(nameof(op)),
    };

    private static bool Holds(long acc, Rel rel) => rel switch
    {
        Lt(var bound) => acc < bound,
        Gt(var bound) => acc > bound,
        _ => throw new ArgumentOutOfRangeException(nameof(rel)),
    };

    /// <summary>Values this command sends into <paramref name="targets"/>.</summary>
    private static IntervalSet Preimage(Cmd cmd, IntervalSet targets) => cmd switch
    {
        Run(var op) => Preimage(op, targets),
        When(var op, Lt(var bound)) =>
            targets.AtLeast(bound).Union(Preimage(op, targets).Below(bound)),
        When(var op, Gt(var bound)) =>
            targets.AtMost(bound).Union(Preimage(op, targets).Above(bound)),
        _ => throw new ArgumentOutOfRangeException(nameof(cmd)),
    };

    private static IntervalSet Preimage(Op op, IntervalSet targets) => op switch
    {
        Add(var value) => targets.Shift(checked(-value)),
        Sub(var value) => targets.Reflect(value),
        _ => throw new ArgumentOutOfRangeException(nameof(op)),
    };
}

//Year 2026 Day 11 : Sprawling Warehouse
// === TEST: Test1 ===
//     [V] Part 1: 3545
//     [V] Part 2: 40
// === Running on Real Data ===
// Year 2026 Day 11 : Sprawling Warehouse
//     Load  : [   4ms |    61KB ]
//     Parse : [  <1ms |   376KB ]
// [V] Part 1: [  <1ms |    16KB ] -> 114416610143
// [V] Part 2: [ 169ms | 31.91MB ] -> 192157933204408
