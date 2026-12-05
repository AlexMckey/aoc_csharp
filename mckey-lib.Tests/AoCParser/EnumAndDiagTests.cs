using McKeyLib.AocParse;

namespace McKeyLib.Tests.AocParse;

public class EnumAndDiagTests
{
    [SelfDelimited]
    public enum Cell
    {
        [Lit("#")] Wall,
        [Lit(".")] Open,
        [Lit("S")] Start,
    }

    public enum Step { U, D, L, R }

    [Fact]
    public void Enum_lit_tokens()
    {
        Assert.Equal(Cell.Wall, "#".Parse<Cell>());
        Assert.Equal(Cell.Open, ".".Parse<Cell>());
        Assert.Equal(Cell.Start, "S".Parse<Cell>());
    }

    [Fact]
    public void Enum_name_tokens()
    {
        Assert.Equal(Step.U, "U".Parse<Step>());
        Assert.Equal(Step.R, "R".Parse<Step>());
        Assert.True("u".ParseOrError<Step>().IsOk);
        Assert.True("North".ParseOrError<Step>().IsErr);
    }

    [Fmt("{kind}{n}")]
    public sealed record CellRun(Cell Kind, int N);

    [Fact]
    public void Enum_glued_to_int() =>
        Assert.Equal(new CellRun(Cell.Wall, 8), "#8".Parse<CellRun>());

    [Fact]
    public void Diagnostics_include_line_col_caret()
    {
        var err = "xx blue".ParseOrError<Layer1Tests.Cube>().ErrorOrNull();
        Assert.NotNull(err);
        Assert.True(err!.Line >= 1);
        Assert.True(err.Col >= 1);
        var text = err.ToString();
        Assert.Contains("parse error at", text);
        Assert.Contains('^', text);
    }

    [Fact]
    public void Trailing_input_is_an_error()
    {
        var err = AoCParser.Int.Parse("42 leftover").ErrorOrNull();
        Assert.NotNull(err);
        Assert.Contains("trailing", err!.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Ints_extract_combinator() =>
        Assert.Equal([3, -10, 4], AoCParser.Ints.Run("x=3 y=-10 z=4"));

    [Fact]
    public void Cursor_preview_always_quotes()
    {
        Assert.Equal("\"short\"", Cursor.Preview("short"));
        Assert.StartsWith("\"abcdefghijklmnop", Cursor.Preview("abcdefghijklmnopqr"));
        Assert.EndsWith("…\"", Cursor.Preview("abcdefghijklmnopqr"));
    }

    [Fact]
    public void Pos_formats()
    {
        Assert.Equal(new McKeyLib.Geometry.Pos(7, 8), "(7,8)".Parse<McKeyLib.Geometry.Pos>());
        Assert.Equal(new McKeyLib.Geometry.Pos(7, 8), "7;8".Parse<McKeyLib.Geometry.Pos>());
        Assert.Equal(new McKeyLib.Geometry.Pos(7, 8), "7 8".Parse<McKeyLib.Geometry.Pos>());
        Assert.True("bad".ParseOrError<McKeyLib.Geometry.Pos>().IsErr);
    }
}
