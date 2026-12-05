using McKeyLib.Parse;

namespace McKeyLib.Tests.Parse;

public class StringParsersTests
{
    [Fact]
    public void AllInts_extracts_signed_numbers()
    {
        Assert.Equal(new[] { -3, 10, 0 }, "x=-3 y=10 z=0".AllInts());
    }

    [Fact]
    public void AllLongs_extracts()
    {
        Assert.Equal(new[] { 1L, -2L, 3L }, "a1b-2c3".AllLongs());
    }

    [Fact]
    public void IntPairs_chunks_by_two()
    {
        Assert.Equal(new[] { (1, 2), (3, 4) }, "1 2 3 4".IntPairs());
        Assert.Equal(new[] { (1, 2) }, "1 2 3".IntPairs()); // odd tail dropped
    }

    [Fact]
    public void Lines_keeps_empty()
    {
        Assert.Equal(new[] { "a", "", "b" }, "a\n\nb".Lines());
    }

    [Fact]
    public void Lines_normalizes_crlf()
    {
        Assert.Equal(new[] { "a", "b" }, "a\r\nb".Lines());
    }

    [Fact]
    public void NonEmptyLines_filters()
    {
        Assert.Equal(new[] { "a", "b" }, "a\n\nb\n".NonEmptyLines());
    }

    [Fact]
    public void Blocks_splits_on_blank_line()
    {
        var blocks = "a\nb\n\nc\nd".Blocks();
        Assert.Equal(2, blocks.Count);
        Assert.Equal("a\nb", blocks[0]);
        Assert.Equal("c\nd", blocks[1]);
    }

    [Fact]
    public void SplitInts_SplitLongs_by_separator()
    {
        Assert.Equal(new[] { 1, 2, 3 }, "1,2,3".SplitInts(","));
        Assert.Equal(new[] { 1L, 2L }, "1 2".SplitLongs(" "));
    }

    [Fact]
    public void SplitPair_and_SplitIntPair()
    {
        Assert.Equal(("foo", "bar baz"), "foo:bar baz".SplitPair(":"));
        Assert.Equal((3, 7), "3  7".SplitIntPair());
    }

    [Fact]
    public void SplitPair_throws_when_missing_sep()
    {
        Assert.Throws<FormatException>(() => "noseparator".SplitPair("|"));
    }

    [Fact]
    public void MatchesMap_maps_regex()
    {
        var words = "a1 b22 c".MatchesMap(@"\w+", m => m.Value);
        Assert.Equal(new[] { "a1", "b22", "c" }, words);
    }

    [Fact]
    public void Parse_throws_ParseException_on_failure()
    {
        var ex = Assert.Throws<ParseException>(() => "oops".Parse(P.Int));
        Assert.Contains("is not Int", ex.Message);
        Assert.False(string.IsNullOrEmpty(ex.Error.Message));
    }

    [Fact]
    public void TryParse_returns_Err_without_throw()
    {
        var r = "oops".TryParse(P.Int);
        Assert.True(r.IsErr);
        Assert.False(r.IsOk);
    }
}
