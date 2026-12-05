using McKeyLib.AocParse;
using McKeyLib.Puzzle;
using McKeyLib.Puzzle.Runner;

namespace AocApp.Year2026.Day04;

using Data = List<Line>;

public sealed class Day04() : DayOf2026<Data>(4, "Perilous Pier")
{
    public override Data Parse(string input) => input.Parse<Data>();

    private bool IsPattern(string source, int len)
    {
        var pattern = source[..len].ToCharArray();
        for (var i = len; i < source.Length; i++)
        {
            if (source[i] == '?') continue;
            if (pattern[i % len] == '?') pattern[i % len] = source[i];
            else if (pattern[i % len] != source[i]) return false;
        }

        return true;
    }

    private int FindPatternLen(string pattern) => 
        Enumerable.Range(1, pattern.Length).First(len => IsPattern(pattern, len));

    public override Answer? Part1(Data input) =>
        input.Select(s => s.Value).Sum(FindPatternLen);

    public override Answer? Part2(Data input) =>
        FindPatternLen(string.Join("", input.Select(s => s.Value)));
    
    public override IReadOnlyList<SampleTest> Tests =>
    [
        new("Test1", "rgbrgbrgbr\n?rv\no??v???y\n??bg?v??\n??b?????\n???", ExpectedPart1: 16),
        new("Test2", "rro??\n?g\n?g???\n??r?????\n??g?\n??\nyy?v?o\n???v\nb?g??\n?y??v?or\n????r?o\n??\n?????\n?r??v?r", ExpectedPart2: 16),
    ];
    
    public override ExpectedResult Expected => new(8221, 1837);
    
    /// <summary>IDE gutter ▶ — full day report (samples + real).</summary>
    public static void Main() => DayRunner.RunAndPrintDay(new Day04());
}

//Year 2026 Day 04 : Perilous Pier
// === TEST: Test1 ===
// [V] Part 1: 16
// [V] Part 2: 29
// === TEST: Test2 ===
// [V] Part 1: 31
// [V] Part 2: 16
// === Running on Real Data ===
//Year 2026 Day 04 : Perilous Pier
//     Load  : [   1ms |   168KB ]
//     Parse : [   1ms |  1.38MB ]
// [V] Part 1: [   1ms |   988KB ] -> 8221
// [V] Part 2: [   3ms |  2.25MB ] -> 1837



