using McKeyLib.AocParse;
using McKeyLib.Puzzle;
using McKeyLib.Puzzle.Runner;

namespace AocApp.Year2024.Day05;

using Rules = HashSet<Rule>;
using Pages = List<int>;

[Fmt("{before}|{after}")]
public readonly record struct Rule(int Before, int After);

[Fmt("{rules:line}\n\n{prints:line}")]
public sealed record Data(HashSet<Rule> Rules, List<List<int>> Prints);

public static class MiddlesList
{
    public static int Middle(this List<int> list) => list[list.Count / 2];
}

/// <summary>2024 Day 5 � Print Queue.</summary>
public sealed class Day05() : DayOf2024<Data>(5, "Print Queue")
{
    public override Data Parse(string input) => input.Parse<Data>();

    public override Answer? Part1(Data data) =>
        data.Prints
            .Where(pages => IsCorrect(data.Rules, pages))
            .Sum(pages => pages.Middle());
    
    private static IComparer<int> PagesComparer(Rules rules) =>
        Comparer<int>.Create((i1, i2) =>
            rules.Contains(new Rule(i1, i2)) ? -1 :
            rules.Contains(new Rule(i2, i1)) ? 1 : 0);

    private static bool IsCorrect(Rules rules, Pages pages)
    {
        foreach (var (i, page1) in pages.Index())
        {
            for (var j = i + 1; j < pages.Count; j++)
            {
                if (rules.Contains(new Rule(pages[j], page1))) return false;
            } 

        }
        return true;
    }

    public override Answer? Part2(Data data) =>
        data.Prints
            .Where(pages => !IsCorrect(data.Rules, pages))
            .Sum(pages =>
            {
                var sorted = pages.OrderBy(x => x, PagesComparer(data.Rules)).ToList();
                return sorted.Middle();
            });
    
    public override ExpectedResult Expected => new(6267, 5184);

    public override IReadOnlyList<SampleTest> Tests =>
    [
        new(
            "Official sample",
            """
            47|53
            97|13
            97|61
            97|47
            75|29
            61|13
            75|53
            29|13
            97|29
            53|29
            61|53
            97|53
            61|29
            47|13
            75|47
            97|75
            47|61
            75|61
            47|29
            75|13
            53|13
            
            75,47,61,53,29
            97,61,53,29,13
            75,29,13
            75,97,47,61,53
            61,13,29
            97,13,75,29,47
            """,
            ExpectedPart1: 143,
            ExpectedPart2: 123)
    ];
    
    /// <summary>IDE gutter ? � full day report (samples + real).</summary>
    public static void Main() => DayRunner.RunAndPrintDay(new Day05());
}

// Year 2024 Day 05 : Print Queue
// === TEST: Official sample ===
//  [V] Part 1: 143
//  [V] Part 2: 123
// === Running on Real Data ===
// Year 2024 Day 05 : Print Queue
//      Load  : [   2ms |   120KB ]
//      Parse : [   3ms |  1.27MB ]
//  [V] Part 1: [  <1ms |    32KB ] -> 6267
//  [V] Part 2: [   1ms |   100KB ] -> 5184
