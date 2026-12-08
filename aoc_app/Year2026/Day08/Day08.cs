using McKeyLib.AocParse;
using McKeyLib.Puzzle;
using McKeyLib.Puzzle.Runner;

namespace AocApp.Year2026.Day08;

[Fmt("Seed: {seed}\nPassword start: {from}\nPassword length: {len}")]
public sealed record Data(Word Seed, long From, int Len);

public sealed class Day08() : DayOf2026<Data>(8, "Word Pass")
{
    public override Data Parse(string input) => input.Parse<Data>();

    public override Answer? Part1(Data data) => PassGen(data);

    public override Answer? Part2(Data data) => FindPassword(data, data.From + 100_000_000_000_000L);

    public override IReadOnlyList<SampleTest> Tests =>
    [
        new(
            "Test1",
            "Seed: abcde\nPassword start: 60\nPassword length: 8",
            ExpectedPart1: "dceacbed",
            ExpectedPart2: "edebcaac"),
    ];

    public override ExpectedResult Expected => new("vvbgdvckbqrdkvcq", "cqrkdgbvdgbvcqqb");

    /// <summary>IDE gutter ▶ — full day report (samples + real).</summary>
    public static void Main() => DayRunner.RunAndPrintDay(new Day08());

    private static string PassGen(Data input)
    {
        var acc = input.Seed.Value;
        var i = 1;
        var need = input.From + input.Len;
        while (acc.Length < need)
        {
            var pref = acc.Substring(i - 1, i);
            acc += string.Concat(pref.Reverse());
            i++;
        }

        return acc.Substring((int)input.From - 1, input.Len);
    }

    private static string FindPassword(Data input, long from)
    {
        var seed = input.Seed.Value;
        var chars = new char[input.Len];
        for (var i = 0; i < input.Len; i++)
            chars[i] = Find(seed, from + i - 1);
        return new string(chars);
    }

    private static char Find(string seed, long index)
    {
        while (index >= seed.Length)
        {
            var n = index - seed.Length;
            var step = TriangularRoot(n);
            index = step + (step - (n - Triangular(step)));
        }

        return seed[(int)index];
    }

    /// <summary><c>k * (k + 1) / 2</c>. The even factor is divided out first.</summary>
    private static long Triangular(long k) =>
        (k & 1L) == 0L ? (k >> 1) * (k + 1) : k * ((k >> 1) + 1L);

    /// <summary>Largest <c>k &gt;= 0</c> such that <c>Triangular(k) &lt;= n</c>.</summary>
    private static long TriangularRoot(long n)
    {
        const long maxK = 4294967295L;
        var lo = 0L;
        var hi = n < maxK ? n : maxK;
        while (lo != hi)
        {
            var mid = lo + (hi - lo) / 2;
            if (Triangular(mid + 1) <= n)
                lo = mid + 1;
            else
                hi = mid;
        }

        return lo;
    }
}

//Year 2026 Day 08 : Word Pass
// === TEST: Test1 ===
//     [V] Part 1: dceacbed
//     [V] Part 2: edebcaac
// === Running on Real Data ===
// Year 2026 Day 08 : Word Pass
//     Load  : [   2ms |    19KB ]
//     Parse : [  <1ms |    12KB ]
// [V] Part 1: [  <1ms |    76KB ] -> vvbgdvckbqrdkvcq
// [V] Part 2: [  <1ms |     8KB ] -> cqrkdgbvdgbvcqqb
