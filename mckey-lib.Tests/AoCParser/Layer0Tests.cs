using McKeyLib.AocParse;
using McKeyLib.Geometry;
using McKeyLib.Grid;

namespace McKeyLib.Tests.AocParse;

public class Layer0Tests
{
    [Fact]
    public void List_int_lines() =>
        Assert.Equal([12, 14, 1969], "12\n14\n1969".Parse<List<int>>());

    [Fact]
    public void List_int_csv_when_no_newlines() =>
        Assert.Equal([1, 9, 10, 3], "1,9,10,3".Parse<List<int>>());

    [Fact]
    public void Sep_forces_comma() =>
        Assert.Equal([10, 20, 30], "10,20,30".Parse<Sep<int>>().ToList());

    [Fact]
    public void List_of_pairs()
    {
        var rows = "3   4\n1  2".Parse<List<(int, int)>>();
        Assert.Equal([(3, 4), (1, 2)], rows);
    }

    [Fact]
    public void List_of_digits()
    {
        var banks = "987\n654".Parse<List<Digits>>();
        Assert.Equal([9, 8, 7], banks[0].ToList());
        Assert.Equal([6, 5, 4], banks[1].ToList());
    }

    [Fact]
    public void Comma_beats_whitespace() =>
        Assert.Equal([1, 2, 3], "1, 2, 3".Parse<List<int>>());

    [Fact]
    public void Explain_prints_ladder()
    {
        var text = AoCParser.ExplainSeparator("1\n2\n3");
        Assert.Contains("selected separator", text);
        Assert.Contains("line", text);
    }

    [Fact]
    public void Trailing_newline_csv_stays_comma()
    {
        Assert.Equal(",", AoCParser.ChooseSeparator("1,2,3\n"));
        Assert.Equal("hws", AoCParser.ChooseSeparator("10 20 30\n"));
        Assert.Equal("line", AoCParser.ChooseSeparator("1\n2\n3\n"));
        Assert.Equal("line", AoCParser.ChooseSeparator("1\n2\n3\n\n"));
        Assert.Equal("glued", AoCParser.ChooseSeparator("1\n\n"));
        Assert.Equal([1, 2, 3], "  1,2,3  ".Parse<List<int>>());
    }

    [Fact]
    public void Grid_char()
    {
        var g = "#.\n.#".Parse<Grid<char>>();
        Assert.Equal(2, g.Width);
        Assert.Equal(2, g.Height);
        Assert.Equal('#', g[new Pos(0, 0)]);
    }

    [Fact]
    public void Word_not_string()
    {
        Assert.Equal("COM", "COM".Parse<Word>().Value);
        var c = new Cursor("COM leftover");
        Assert.Equal("COM", AoCParser.Word.ParseFrom(c).GetOrThrow().Value);
        Assert.Equal(" leftover", c.Rest);
    }

    [Fact]
    public void Rest_takes_remainder() =>
        Assert.Equal("anything here", "anything here".Parse<Rest>().Value);

    [Fact]
    public void Packed_dirs_use_glued()
    {
        Assert.Equal([Dir.N, Dir.E, Dir.S, Dir.W], "^>v<".Parse<List<Dir>>());
        Assert.True("^>v<x".ParseOrError<List<Dir>>().IsErr);
    }

    [Fact]
    public void Layer1_wrong_nesting_names_separator()
    {
        var err = "1 2\n3 4".ParseOrError<List<int>>().ErrorOrNull();
        Assert.NotNull(err);
        Assert.Contains("separator", err!.Message);
        Assert.Contains("Layer 1", err.Message);
    }

    [Fact]
    public void Int_does_not_skip_leading_space()
    {
        Assert.Equal(42, AoCParser.Int.Run("42"));
        Assert.True(AoCParser.Int.Parse(" 42").IsErr);
        Assert.True(AoCParser.Int.ParseExact("42\n").IsErr);
        Assert.Equal(42, AoCParser.Int.Run("42\n"));
    }
}
