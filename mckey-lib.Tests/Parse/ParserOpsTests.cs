using McKeyLib.Parse;

namespace McKeyLib.Tests.Parse;

public class ParserOpsTests
{
    [Fact]
    public void Map_transforms_success()
    {
        var p = P.Int.Map(n => n * 2);
        Assert.Equal(10, "5".Parse(p));
    }

    [Fact]
    public void Map_preserves_error()
    {
        var err = "x".TryParse(P.Int.Map(n => n * 2));
        Assert.True(err.IsErr);
    }

    [Fact]
    public void FlatMap_chains()
    {
        Parser<int> evenOnly = s =>
        {
            var r = P.Int(s);
            return r.FlatMap(n => n % 2 == 0
                ? Parsed<int>.Success(n)
                : Parsed<int>.Fail("odd"));
        };
        Assert.Equal(4, "4".Parse(evenOnly));
        Assert.True("3".TryParse(evenOnly).IsErr);
    }

    [Fact]
    public void Or_falls_back()
    {
        var p = P.Int.Or(P.String.Trimmed().Map(_ => -1));
        Assert.Equal(7, "7".Parse(p));
        Assert.Equal(-1, "nope".Parse(p));
    }

    [Fact]
    public void Trimmed_before_parse()
    {
        // P.Int already trims; Char after Trimmed on multi-space is still multi-char without
        Assert.Equal(42, "  42  ".Parse(P.Int));
        Assert.Equal('z', "  z  ".Parse(P.Char));
    }

    [Fact]
    public void ParserError_Prepend_builds_path()
    {
        var e = new ParserError("bad").Prepend("y").Prepend("Line[1]");
        Assert.Equal("Line[1].y", e.Path);
        Assert.Equal("Error at Line[1].y: bad", e.ToString());
    }

    [Fact]
    public void Parsed_GetOrThrow_ok()
    {
        Assert.Equal(1, Parsed<int>.Success(1).GetOrThrow());
    }

    [Fact]
    public void Parsed_GetOrThrow_err()
    {
        var ex = Assert.Throws<ParseException>(() =>
            Parsed<int>.Fail("nope", "x").GetOrThrow());
        Assert.Equal("x", ex.Error.Path);
    }
}
