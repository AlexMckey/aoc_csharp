using McKeyLib.AocParse;
using McKeyLib.Puzzle;
using McKeyLib.Puzzle.Runner;
using McKeyLib.Traverse;

namespace AocApp.Year2026.Day05;

using Data = List<Key>;

public abstract record Key;

[Fmt("[{d}]")]
public sealed record Dig(int D) : Key;

[Fmt("[*{d}]")]
public sealed record Mul(int D) : Key;

[Fmt("[/{d}]")]
public sealed record Div(int D) : Key;

[Fmt("[{d1}->{d2}]")]
public sealed record Rep(char D1, char D2) : Key;

[Fmt("[oct]")]
public sealed record Oct : Key;

[Fmt("[bksp]")]
public sealed record Bksp : Key;

public sealed class Day05() : DayOf2026<Data>(5, "Rhythmic Factory")
{
    public override Data Parse(string input) => input.Parse<Data>();

    /// <summary>Scala <c>eval</c>.</summary>
    public static int Eval(int v, Key k) => k switch
    {
        Dig(var d) => v == 0 ? d : v * 10 + d,
        Mul(var d) => v * d,
        Div(var d) => v / d,
        Rep(var d1, var d2) => int.Parse(v.ToString().Replace(d1, d2)),
        Oct => int.Parse(Convert.ToString(v, 8)),
        Bksp => v >= 10 ? v / 10 : 0,
        _ => throw new ArgumentOutOfRangeException(nameof(k)),
    };

    private int EvalProg(IEnumerable<Key> prog) =>
        prog.Aggregate(0, Eval);

    /// <summary><c>keys × keys × keys</c>, including repeats, in list order.</summary>
    private IEnumerable<Key[]> ThreeKeyProg(List<Key> keys) =>
        from a in keys
        from b in keys
        from c in keys
        select new[] { a, b, c };

    public override Answer? Part1(Data input) =>
        ThreeKeyProg(input).Select(EvalProg).Distinct().Sum();

    public override Answer? Part2(Data input) =>
        Bfs.Flood(0, sum => input.Select(key => Eval(sum, key)).Where(num => num <= 9999)).Sum();
    
    public override IReadOnlyList<SampleTest> Tests =>
    [
        new("Test1", "[9] [*9] [/2] [1->9] [oct] [bksp]", ExpectedPart1: 4268, 35332647),
    ];
    
    public override ExpectedResult Expected => new(21813, 41811222);
    
    /// <summary>IDE gutter ▶ — full day report (samples + real).</summary>
    public static void Main() => DayRunner.RunAndPrintDay(new Day05());
}

// Year 2026 Day 05 : Rhythmic Factory
// === TEST: Test1 ===
// [V] Part 1: 4268
// [V] Part 2: 35332647
// === Running on Real Data ===
// Year 2026 Day 05 : Rhythmic Factory
//     Load  : [   2ms |    18KB ]
//     Parse : [  <1ms |    32KB ]
// [V] Part 1: [   1ms |    56KB ] -> 21813
// [V] Part 2: [  15ms |  4.48MB ] -> 41811222




