using McKeyLib.Collections;
using McKeyLib.Parse;

namespace McKeyLib.Tests.Parse;

public class ProductParserTests
{
    private sealed record Point(int X, int Y);
    private sealed record Triple(int A, string B, long C);

    [Fact]
    public void SplitMap_with_build_and_labels()
    {
        var p = P.SplitMap(",", P.Int, P.Int, (x, y) => (x, y), ["x", "y"]);
        Assert.Equal((3, 7), "3, 7".Parse(p));
    }

    [Fact]
    public void Splits_tuple_default()
    {
        Assert.Equal((1, 2), "1|2".Parse(P.Splits(@"\|", P.Int, P.Int)));
        Assert.Equal((1, 2, 3), "1-2-3".Parse(P.Splits("-", P.Int, P.Int, P.Int)));
    }

    [Fact]
    public void SplitMap_three_with_build()
    {
        var p = P.SplitMap(
            @"\s+",
            P.Int,
            P.String.Trimmed(),
            P.Long,
            (a, b, c) => new Triple(a, b, c));
        Assert.Equal(new Triple(1, "x", 9L), "1 x 9".Parse(p));
    }

    [Fact]
    public void SplitMap_missing_field()
    {
        var p = P.SplitMap(",", P.Int, P.Int, P.Int, (x, y, z) => (x, y, z), ["x", "y", "z"]);
        var err = "1, 2".TryParse(p);
        var e = Assert.IsType<Parsed<(int, int, int)>.Err>(err);
        Assert.Contains("Missing field 'z'", e.Error.ToString());
    }

    [Fact]
    public void Splits_extra_tokens()
    {
        var p = P.Splits(",", P.Int, P.Int);
        var err = "1,2,3".TryParse(p);
        var e = Assert.IsType<Parsed<(int, int)>.Err>(err);
        Assert.Contains("Extra tokens", e.Error.Message);
    }

    [Fact]
    public void Splits_field_type_error_uses_label()
    {
        var p = P.Splits(",", P.Int, P.Int, labels: ["x", "y"]);
        var err = "1, oops".TryParse(p);
        var e = Assert.IsType<Parsed<(int, int)>.Err>(err);
        Assert.Contains("y", e.Error.ToString());
        Assert.Contains("is not Int", e.Error.ToString());
    }

    [Fact]
    public void Splits_whitespace_regex_delim()
    {
        Assert.Equal((10L, 20L), "10   20".Parse(P.Splits(@"\s+", P.Long, P.Long)));
    }

    [Fact]
    public void MatchMap_regex_groups()
    {
        var p = P.MatchMap(
            @"(\w+)\s+(-?\d+)",
            P.String.Trimmed(),
            P.Int,
            (name, n) => (name, n),
            ["name", "n"]);
        Assert.Equal(("foo", -42), "foo -42".Parse(p));
    }

    [Fact]
    public void Matches_tuple_default()
    {
        var p = P.Matches(@"(\d+),(\d+)", P.Int, P.Int);
        Assert.Equal((3, 7), "3,7".Parse(p));
    }

    [Fact]
    public void Matches_requires_full_match()
    {
        var p = P.Matches(@"(\d+),(\d+)", P.Int, P.Int);
        var err = "3,7 trailing".TryParse(p);
        Assert.True(err.IsErr);
        Assert.Contains("did not match entire input",
            err is Parsed<(int, int)>.Err e ? e.Error.Message : "");
    }

    [Fact]
    public void MatchMap_three_groups_with_build()
    {
        var p = P.MatchMap(
            @"(\w+)=(-?\d+)\s+(\w+)",
            P.String.Trimmed(),
            P.Int,
            P.String.Trimmed(),
            (k, v, unit) => (k, v, unit));
        Assert.Equal(("temp", -5, "C"), "temp=-5 C".Parse(p));
    }

    [Fact]
    public void Splits_Map_Create_record()
    {
        var p = P.Splits(",", P.Int, P.Int).Map(t => t.Create<Point>());
        Assert.Equal(new Point(4, 5), "4,5".Parse(p));
    }

    [Fact]
    public void SplitMap_directly_to_record()
    {
        var p = P.SplitMap(",", P.Int, P.Int, (x, y) => new Point(x, y));
        Assert.Equal(new Point(3, 7), "3, 7".Parse(p));
    }
}
