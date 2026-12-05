using McKeyLib.Parse;

namespace McKeyLib.Tests.Parse;

public class ReflectParserTests
{
    private sealed record Point(int X, int Y);
    private sealed record Named(string Name, int Value);
    private sealed record Mixed(int A, long B, string C, bool D);

    [Fact]
    public void SplitTo_record_from_delim()
    {
        var p = P.Lines(P.SplitTo<Point>(@",\s*"));
        var pts = "3, 7\n1, 2".Parse(p);
        Assert.Equal(2, pts.Count);
        Assert.Equal(new Point(3, 7), pts[0]);
        Assert.Equal(new Point(1, 2), pts[1]);
    }

    [Fact]
    public void SplitTo_record_field_error_uses_param_name()
    {
        var err = "3, oops".TryParse(P.SplitTo<Point>(@",\s*"));
        var e = Assert.IsType<Parsed<Point>.Err>(err);
        Assert.Contains("Y", e.Error.ToString()); // primary ctor param name
    }

    [Fact]
    public void MatchTo_record_from_groups()
    {
        var p = P.MatchTo<Named>(@"(\w+)=(-?\d+)");
        Assert.Equal(new Named("score", -3), "score=-3".Parse(p));
    }

    [Fact]
    public void MatchTo_rejects_partial()
    {
        var err = "score=-3 extra".TryParse(P.MatchTo<Named>(@"(\w+)=(-?\d+)"));
        Assert.True(err.IsErr);
    }

    [Fact]
    public void SplitTo_mixed_scalar_types()
    {
        var p = P.SplitTo<Mixed>(@"\s+");
        Assert.Equal(new Mixed(1, 2L, "go", true), "1 2 go true".Parse(p));
    }

    [Fact]
    public void SplitTo_arity_mismatch_missing()
    {
        var err = "1".TryParse(P.SplitTo<Point>(","));
        Assert.True(err.IsErr);
        Assert.Contains("Missing field", err is Parsed<Point>.Err e ? e.Error.Message : "");
    }
}
