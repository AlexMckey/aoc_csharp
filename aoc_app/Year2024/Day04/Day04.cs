using McKeyLib.AocParse;
using McKeyLib.Geometry;
using McKeyLib.Grid;
using McKeyLib.Puzzle;
using McKeyLib.Puzzle.Runner;

namespace AocApp.Year2024.Day04;

/// <summary>2024 Day 4 — Ceres Search.</summary>
public sealed class Day04() : DayOf2024<Grid<char>>(4, "Ceres Search")
{
    public override Grid<char> Parse(string input) => input.Parse<Grid<char>>();

    // Самый быстрый вариант
    static bool MatchesWord(Grid<char> g, Pos start, Dir d, ReadOnlySpan<char> word)
    {
        for (var i = 0; i < word.Length; i++)
        {
            var p = start + d.Offset() * i;
            if (!g.TryGet(p, out var c) || c != word[i])
                return false;
        }
        return true;
    }
    // Без Ray - только геометрия
    // static bool MatchesWord(Grid<char> g, Pos start, Dir d, string word) =>
    //     Enumerable.Range(0, word.Length)
    //         .All(i => g.TryGet(start + d.Offset() * i, out var c) && c == word[i]);
    // static bool MatchesWord(Grid<char> g, Pos start, Dir d, string word) =>
    //     g.Ray(start, d)
    //         .Take(word.Length)
    //         .Select(t => t.Value)
    //         .SequenceEqual(word);
    
    public override Answer? Part1(Grid<char> data) => 
        data.FindAll(c => c == 'X')
            .Sum(p => Dirs.All8
                .Count(d => MatchesWord(data, p, d, "XMAS")));

    static bool IsXmasCenter(Grid<char> g, Pos p) =>
        Dirs.Diag.Count(d =>
            g.TryGet(p + d.Offset(), out var c1) && c1 == 'M' &&
            g.TryGet(p + d.Flip().Offset(), out var c2) && c2 == 'S'
        ) == 2;

    public override Answer? Part2(Grid<char> data) =>
        data.FindAll('A').Count(p => IsXmasCenter(data, p));
    
    public override ExpectedResult Expected => new(2549, 2003);

    public override IReadOnlyList<SampleTest> Tests =>
    [
        new(
            "Official sample",
            """
            MMMSXXMASM
            MSAMXMSMSA
            AMXSXMAAMM
            MSAMASMSMX
            XMASAMXAMM
            XXAMMXXAMA
            SMSMSASXSS
            SAXAMASAAA
            MAMMMXMMMM
            MXMXAXMASX
            """,
            ExpectedPart1: 18,
            ExpectedPart2: 9)
    ];
    
    /// <summary>IDE gutter ▶ — full day report (samples + real).</summary>
    public static void Main() => DayRunner.RunAndPrintDay(new Day04());
}

// Year 2024 Day 04 : Ceres Search
// === TEST: Official sample ===
//  [V] Part 1: 18
//  [V] Part 2: 9
// === Running on Real Data ===
// Year 2024 Day 04 : Ceres Search
//      Load  : [   3ms |   152KB ]
//      Parse : [  <1ms |   143KB ]
//  [V] Part 1: [  18ms |   356KB ] -> 2549
//  [V] Part 2: [   2ms |   476KB ] -> 2003
