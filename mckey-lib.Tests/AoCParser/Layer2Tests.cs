using McKeyLib.AocParse;
using McKeyLib.Geometry;

namespace McKeyLib.Tests.AocParse;

public class Layer2Tests
{
    [Fact]
    public void Int_signed()
    {
        Assert.Equal(42, AoCParser.Int.Run("42"));
        Assert.Equal(-7, AoCParser.Int.Run("-7"));
        Assert.Equal(3, AoCParser.Int.Run("+3"));
        Assert.True(AoCParser.Int.Parse("  -7").IsErr);
    }

    [Fact]
    public void SepBy_csv() =>
        Assert.Equal([1, 2, 3], AoCParser.Int.SepBy(",").Run("1,2,3"));

    [Fact]
    public void SepBy_hws() =>
        Assert.Equal([1, 2], AoCParser.Int.SepBy("hws").Run("1  2"));

    [Fact]
    public void SepBy_is_strict()
    {
        Assert.True(AoCParser.Int.SepBy(";").Parse("1\n2").IsErr);
        Assert.Equal([1, 2], AoCParser.Int.SepBy(";").Run("1;2"));
        Assert.True(AoCParser.Int.SepBy(",").Parse("1,,2").IsErr);
        Assert.Equal([1, 2], AoCParser.Int.SepBy(",", dropEmpty: true).Run("1,,2"));
    }

    [Fact]
    public void Pair_two_wires()
    {
        var (a, b) = AoCParser.Int.SepBy(",").Pair("\n").Run("1,2\n3,4");
        Assert.Equal([1, 2], a);
        Assert.Equal([3, 4], b);
    }

    [Fact]
    public void Many_digits_grid()
    {
        var layers = AoCParser.DigitGrid(2, 2).Many().Run("12345678");
        Assert.Equal(2, layers.Count);
        Assert.Equal(1, layers[0][new Pos(0, 0)]);
        Assert.Equal(5, layers[1][new Pos(0, 0)]);
    }

    [Fact]
    public void Ints_extract() =>
        Assert.Equal([-3, 10], AoCParser.Ints.Run("x=-3 y=10"));

    [Fact]
    public void Dir_glued_to_int()
    {
        var c = new Cursor("R8");
        var d = AoCParser.Dir.ParseFrom(c).GetOrThrow();
        var n = AoCParser.Int.ParseFrom(c).GetOrThrow();
        Assert.Equal(Dir.E, d);
        Assert.Equal(8, n);
    }

    [Fact]
    public void DiscardUntilReady_skips_junk()
    {
        var c = new Cursor("=+7");
        AoCParser.DiscardUntilReady(AoCParser.Int).ParseFrom(c).GetOrThrow();
        Assert.Equal(7, AoCParser.Int.ParseFrom(c).GetOrThrow());
    }

    [Fact]
    public void Either_prefers_left()
    {
        var p = AoCParser.Either(AoCParser.Lit("foo").Into(_ => 1), AoCParser.Lit("bar").Into(_ => 2));
        Assert.Equal(1, p.Run("foo"));
        Assert.Equal(2, p.Run("bar"));
    }

    [Fact]
    public void Either_merges_expected_at_same_offset()
    {
        var err = AoCParser.Either(AoCParser.Lit("foo"), AoCParser.Lit("bar")).Parse("baz").ErrorOrNull();
        Assert.NotNull(err);
        Assert.Contains("one of", err!.Message);
    }

    [Fact]
    public void Double_stops_at_delimiter()
    {
        Assert.Equal([3.14, 2.0], AoCParser.Double.SepBy(",").Run("3.14,2"));
        Assert.Equal(-25.0, AoCParser.Double.Run("-2.5e1"));
    }

    [Fact]
    public void Boolean_whole_token()
    {
        Assert.True(AoCParser.Boolean.Run("true"));
        Assert.False(AoCParser.Boolean.Run("FALSE"));
        Assert.True(AoCParser.Boolean.Parse("yes").IsErr);
        Assert.True(AoCParser.Boolean.Parse("1").IsErr);
        Assert.True(AoCParser.Boolean.Parse("trueish").IsErr);
        Assert.True(AoCParser.Boolean.Parse("10").IsErr);
    }

    [Fact]
    public void Glued_repeats_across_newlines() =>
        Assert.Equal(
            [Dir.N, Dir.E, Dir.S, Dir.W, Dir.N],
            AoCParser.Dir.Glued().Run("^>v<\n^"));

    [Fact]
    public void SplitRanges_rejects_multi_char_sep_crossing_window()
    {
        var ranges = Sep.SplitRanges("ab->cd", 0, 3, new Sep.Exact("->"));
        Assert.Equal([(0, 3)], ranges);
    }

    [Fact]
    public void Named_sep_specs()
    {
        Assert.True(Sep.TryParseSpec("hws", out var hws, out _));
        Assert.IsType<Sep.Hws>(hws);
        Assert.True(Sep.TryParseSpec("line", out var line, out _));
        Assert.Equal("line", line.Key);
        Assert.False(Sep.TryParseSpec("nl", out _, out _));
        Assert.False(Sep.TryParseSpec("", out _, out _));
        Assert.True(Sep.TryParseSpec("comma", out var comma, out _));
        Assert.True(comma is Sep.Exact { Value: ",", PadHws: true });
        Assert.Equal([1, 2, 3], AoCParser.Int.SepBy("comma").Run("1, 2, 3"));
        Assert.True(AoCParser.Int.SepBy(",").Parse("1, 2, 3").IsErr);
        Assert.False(Sep.TryParseSpec("''", out _, out _));
        Assert.False(Sep.TryParseSpec("'\\r'", out _, out _));
        Assert.True(Sep.TryParseSpec("'\\n'", out var nl, out _));
        Assert.Equal("\n", ((Sep.Exact)nl).Value);
    }
}
