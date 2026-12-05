using McKeyLib.Parse;

namespace McKeyLib.Tests.Parse;

public class AtomParserTests
{
    [Theory]
    [InlineData("42", 42)]
    [InlineData("  -7  ", -7)]
    [InlineData("0", 0)]
    public void Int_parses(string input, int expected) =>
        Assert.Equal(expected, input.Parse(P.Int));

    [Fact]
    public void Int_rejects_non_number()
    {
        var err = "abc".TryParse(P.Int);
        Assert.True(err.IsErr);
        Assert.Contains("is not Int", err is Parsed<int>.Err e ? e.Error.Message : "");
    }

    [Fact]
    public void Long_parses_large()
    {
        Assert.Equal(9_000_000_000_000L, "9000000000000".Parse(P.Long));
    }

    [Theory]
    [InlineData("3.14", 3.14)]
    [InlineData("-0.5", -0.5)]
    [InlineData("1e3", 1000.0)]
    public void Double_parses_invariant(string input, double expected) =>
        Assert.Equal(expected, input.Parse(P.Double), precision: 9);

    [Fact]
    public void String_preserves_whitespace()
    {
        Assert.Equal("  hi  ", "  hi  ".Parse(P.String));
    }

    [Fact]
    public void String_Trimmed_strips()
    {
        Assert.Equal("hi", "  hi  ".Parse(P.String.Trimmed()));
    }

    [Theory]
    [InlineData("x", 'x')]
    [InlineData(" # ", '#')]
    public void Char_single(string input, char expected) =>
        Assert.Equal(expected, input.Parse(P.Char));

    [Fact]
    public void Char_rejects_empty_and_multi()
    {
        Assert.True("".TryParse(P.Char).IsErr);
        Assert.True("ab".TryParse(P.Char).IsErr);
    }

    [Theory]
    [InlineData("true", true)]
    [InlineData("TRUE", true)]
    [InlineData("1", true)]
    [InlineData("false", false)]
    [InlineData("0", false)]
    public void Boolean_parses(string input, bool expected) =>
        Assert.Equal(expected, input.Parse(P.Boolean));

    [Fact]
    public void Boolean_rejects_unknown() =>
        Assert.True("yes".TryParse(P.Boolean).IsErr);
}
