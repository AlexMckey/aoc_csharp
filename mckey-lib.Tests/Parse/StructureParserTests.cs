using McKeyLib.Collections;
using McKeyLib.Parse;

namespace McKeyLib.Tests.Parse;

public class StructureParserTests
{
    private sealed record Rule(int Before, int After);
    private readonly record struct Day05Data(HashSet<Rule> Rules, List<int[]> Updates);

    [Fact]
    public void Lines_parses_each_line()
    {
        var r = "1\n2\n3".Parse(P.Lines(P.Int));
        Assert.Equal(new[] { 1, 2, 3 }, r);
    }

    [Fact]
    public void Lines_keeps_empty_line_slot()
    {
        // empty middle line fails Int
        var err = "1\n\n3".TryParse(P.Lines(P.Int));
        Assert.True(err.IsErr);
        Assert.Contains("Line[1]", err is Parsed<IReadOnlyList<int>>.Err e ? e.Error.ToString() : "");
    }

    [Fact]
    public void NonEmptyLines_skips_blank()
    {
        Assert.Equal(new[] { 1, 2 }, "1\n\n2".Parse(P.NonEmptyLines(P.Int)));
    }

    [Fact]
    public void NonEmptyLines_path_uses_original_index()
    {
        // line 0 ok, line 1 empty (skipped), line 2 bad
        var err = "1\n\noops".TryParse(P.NonEmptyLines(P.Int));
        var e = Assert.IsType<Parsed<IReadOnlyList<int>>.Err>(err);
        Assert.Contains("Line[2]", e.Error.ToString());
    }

    [Fact]
    public void Lines_Splits_path_on_error()
    {
        var point = P.Splits(",", P.Int, P.Int, labels: ["x", "y"]);
        var err = "1, 2\n4, oops".TryParse(P.Lines(point));
        var e = Assert.IsType<Parsed<IReadOnlyList<(int, int)>>.Err>(err);
        Assert.Contains("Line[1]", e.Error.ToString());
        Assert.Contains("y", e.Error.ToString());
    }

    [Fact]
    public void Blocks_homogeneous()
    {
        var input = """
            1
            2

            3
            4
            """;
        var blocks = input.Parse(P.Blocks(P.NonEmptyLines(P.Int)));
        Assert.Equal(2, blocks.Count);
        Assert.Equal(new[] { 1, 2 }, blocks[0]);
        Assert.Equal(new[] { 3, 4 }, blocks[1]);
    }

    [Fact]
    public void Blocks_path_on_error()
    {
        var input = """
            1

            x
            """;
        var err = input.TryParse(P.Blocks(P.NonEmptyLines(P.Int)));
        var e = Assert.IsType<Parsed<IReadOnlyList<IReadOnlyList<int>>>.Err>(err);
        Assert.Contains("Block[1]", e.Error.ToString());
    }

    [Fact]
    public void Blocks_two_heterogeneous()
    {
        var input = """
            47|53
            97|13

            75,47,61
            97,61,53
            """;

        var parser = P.Blocks(
            P.Lines(P.Splits(@"\|", P.Int, P.Int).Map(t => t.Create<Rule>())).ToHashSet(),
            P.Lines(P.SplitSeq(",", P.Int).ToArray()).ToList());

        var (rules, updates) = input.Parse(parser);
        Assert.Equal(2, rules.Count);
        Assert.Contains(new Rule(47, 53), rules);
        Assert.Equal(2, updates.Count);
        Assert.Equal(new[] { 75, 47, 61 }, updates[0]);
    }

    [Fact]
    public void Blocks_three()
    {
        var input = """
            a

            1
            2

            x,y
            """;
        var (s, nums, pair) = input.Parse(
            P.Blocks(
                P.String.Trimmed(),
                P.NonEmptyLines(P.Int),
                P.Splits(",", P.String.Trimmed(), P.String.Trimmed())));
        Assert.Equal("a", s);
        Assert.Equal(new[] { 1, 2 }, nums);
        Assert.Equal(("x", "y"), pair);
    }

    [Fact]
    public void Blocks_Map_Create_Data_record()
    {
        var input = """
            1|2

            3,4
            """;

        var data = input.Parse(
            P.Blocks(
                P.Lines(P.Splits(@"\|", P.Int, P.Int).Map(t => t.Create<Rule>())).ToHashSet(),
                P.Lines(P.SplitSeq(",", P.Int).ToArray()).ToList()
            ).Map(t => t.Create<Day05Data>()));

        Assert.Single(data.Rules);
        Assert.Single(data.Updates);
    }

    [Fact]
    public void Blocks_wrong_count_fails()
    {
        var err = "only-one".TryParse(P.Blocks(P.String, P.String));
        Assert.True(err.IsErr);
        Assert.Contains("Expected 2 blocks",
            err is Parsed<(string, string)>.Err e ? e.Error.Message : "");
    }

    [Fact]
    public void Blocks_path_prefixes_block()
    {
        var input = """
            1

            bad
            """;
        var err = input.TryParse(P.Blocks(P.Int, P.Int));
        var e = Assert.IsType<Parsed<(int, int)>.Err>(err);
        Assert.Contains("Block[1]", e.Error.ToString());
    }

    [Fact]
    public void LeadingBlocks_same_then_different_tail()
    {
        var input = """
            1 2
            3 4

            5 6
            7 8

            meta: 99
            """;

        var row = P.Splits(@"\s+", P.Int, P.Int);
        var grid = P.Lines(row);
        var meta = P.MatchMap(
            @"(meta):\s*(-?\d+)",
            P.String.Trimmed(),
            P.Int,
            static (_, n) => n);

        var (grids, m) = input.Parse(P.LeadingBlocks(grid, meta));
        Assert.Equal(2, grids.Count);
        Assert.Equal((1, 2), grids[0][0]);
        Assert.Equal((7, 8), grids[1][1]);
        Assert.Equal(99, m);
    }

    [Fact]
    public void LeadingBlocks_single_block_is_only_last()
    {
        var (body, last) = "42".Parse(P.LeadingBlocks(P.Int, P.Int));
        Assert.Empty(body);
        Assert.Equal(42, last);
    }

    [Fact]
    public void LeadingBlocks_path_on_body_error()
    {
        var input = """
            1
            oops

            9
            """;
        var err = input.TryParse(P.LeadingBlocks(P.Lines(P.Int), P.Int));
        var e = Assert.IsType<Parsed<(IReadOnlyList<IReadOnlyList<int>>, int)>.Err>(err);
        Assert.Contains("Block[0]", e.Error.ToString());
    }

    [Fact]
    public void LeadingBlocks_path_on_last_error()
    {
        var input = """
            1

            bad
            """;
        var err = input.TryParse(P.LeadingBlocks(P.Int, P.Int));
        var e = Assert.IsType<Parsed<(IReadOnlyList<int>, int)>.Err>(err);
        Assert.Contains("Block[1]", e.Error.ToString());
    }

    [Fact]
    public void SplitSeq_comma_ints()
    {
        Assert.Equal(new[] { 1, 2, 3 }, "1,2,3".Parse(P.SplitSeq(",", P.Int)));
    }

    [Fact]
    public void SplitSeq_drops_empty_by_default()
    {
        // trailing comma would produce empty token
        Assert.Equal(new[] { 1, 2 }, "1,2,".Parse(P.SplitSeq(",", P.Int)));
    }

    [Fact]
    public void SplitSeq_path_on_bad_token()
    {
        var err = "1,x,3".TryParse(P.SplitSeq(",", P.Int));
        var e = Assert.IsType<Parsed<IReadOnlyList<int>>.Err>(err);
        Assert.Contains("Split[1]", e.Error.ToString());
    }

    [Fact]
    public void Ints_and_Longs_from_noisy_text()
    {
        Assert.Equal(new[] { 1, -2 }, "a1b-2c".Parse(P.Ints));
        Assert.Equal(new[] { 1L, -2L }, "a1b-2c".Parse(P.Longs));
    }

    [Fact]
    public void MatchedSeq_custom_pattern()
    {
        var words = "aa bb cc".Parse(P.MatchedSeq(@"\w+", P.String));
        Assert.Equal(new[] { "aa", "bb", "cc" }, words);
    }

    [Fact]
    public void Collection_adapters()
    {
        Assert.IsType<List<int>>("1\n2".Parse(P.Lines(P.Int).ToList()));
        Assert.IsType<int[]>("1,2".Parse(P.SplitSeq(",", P.Int).ToArray()));
        Assert.IsType<HashSet<int>>("1\n2\n1".Parse(P.Lines(P.Int).ToHashSet()));
        Assert.Equal(2, "1\n2\n1".Parse(P.Lines(P.Int).ToHashSet()).Count);
    }
}
