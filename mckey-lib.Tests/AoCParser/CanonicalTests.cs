using McKeyLib.AocParse;
using McKeyLib.Geometry;

namespace McKeyLib.Tests.AocParse;

public class CanonicalTests
{
    [Fact]
    public void Trailing_nl_does_not_mask_csv() =>
        Assert.Equal([1, 2, 3], "1,2,3\n".Parse<List<int>>());

    [Fact]
    public void Trailing_nl_does_not_mask_spaces() =>
        Assert.Equal([10, 20, 30], "10 20 30\n".Parse<List<int>>());

    [Fact]
    public void Triple_blank_is_still_blocks() =>
        Assert.Equal([1, 2, 3], "1\n\n2\n\n\n3".Parse<List<int>>());

    [Fact]
    public void Double_comma_is_an_error()
    {
        var err = "1,,2".ParseOrError<List<int>>().ErrorOrNull();
        Assert.NotNull(err);
    }

    [Fact]
    public void Rows_keep_middle_blank_drop_trailing_nl()
    {
        var sheet = "a\n\nb\n".Parse<Sheet>();
        Assert.Equal(["a", "", "b"], sheet.Rows.Select(r => r.Value));
    }

    [Fact]
    public void Optional_via_combinator()
    {
        var p = AoCParser.Int.Opt();
        Assert.True(p.Parse("").IsOk);
        Assert.Equal(5, p.Run("5"));
        Assert.True(AoCParser.Int.Parse(" 5").IsErr);
    }

    [Fact]
    public void Enum_ignore_case_not_initial()
    {
        Assert.Equal(Color.Red, "red".Parse<Color>());
        Assert.Equal(Color.Blue, "Blue".Parse<Color>());
        Assert.True("G".ParseOrError<Color>().IsErr);
        Assert.Equal(Color.Green, "GREEN".Parse<Color>());
    }

    [Fact]
    public void Sealed_record_sum()
    {
        Assert.Equal(new Toggle(1, 2), "toggle x=1, y=2".Parse<Cmd>());
        Assert.Equal(new TurnOn(3, 4), "turn on x=3..4".Parse<Cmd>());
    }

    [Fact]
    public void Nested_error_keeps_absolute_line()
    {
        var err = "12\nxx\n14".ParseOrError<List<int>>().ErrorOrNull();
        Assert.NotNull(err);
        Assert.Equal(2, err!.Line);
    }

    [Fmt("{rows:\n}")]
    public sealed record Sheet(List<Line> Rows);

    public enum Color { Red, Green, Blue }

    public abstract record Cmd;

    [Fmt("toggle x={x}, y={y}")]
    public sealed record Toggle(int X, int Y) : Cmd;

    [Fmt("turn on x={a}..{b}")]
    public sealed record TurnOn(int A, int B) : Cmd;
}
