using McKeyLib.AocParse;
using McKeyLib.Geometry;
using McKeyLib.Grid;

namespace McKeyLib.Tests.AocParse;

public class Layer1Tests
{
    [Fmt("{cnt} {color}")]
    public sealed record Cube(int Cnt, Word Color);

    [Fmt("{cubes:, }")]
    public sealed record Round(List<Cube> Cubes);

    [Fmt("Game {id}: {rounds:; }")]
    public sealed record Game(int Id, List<Round> Rounds);

    [Fmt("{center}){sat}")]
    public sealed record Orbit(Word Center, Word Sat);

    [Fmt("{from}-{to}")]
    public sealed record Range(int From, int To);

    [Fmt("Card ~{id}: {win:hws} | {you:hws}")]
    public sealed record Card(int Id, List<int> Win, List<int> You);

    [Fmt("{vals:,}")]
    public sealed record Csv(List<int> Vals);

    [Fmt("{from}-to-{to} map:")]
    public sealed record MapHeader(Word From, Word To);

    [Fmt("{{{inner}}}")]
    public sealed record Braced(int Inner);

    [Fmt("A: {a}\nB: {b}")]
    public sealed record Rec(int A, int B);

    [Fmt("{items:blocks}")]
    public sealed record Recs(List<Rec> Items);

    public sealed record Wrap(int N);

    [Fact]
    public void Cube_round_game()
    {
        Assert.Equal(new Cube(3, new Word("blue")), "3 blue".Parse<Cube>());

        var round = "1 red, 2 green, 3 blue".Parse<Round>();
        Assert.Equal(3, round.Cubes.Count);
        Assert.Equal("red", round.Cubes[0].Color.Value);

        var game = "Game 1: 3 blue, 4 red; 1 red, 2 green, 6 blue".Parse<Game>();
        Assert.Equal(1, game.Id);
        Assert.Equal(2, game.Rounds.Count);
        Assert.Equal(["blue", "red"], game.Rounds[0].Cubes.Select(c => c.Color.Value));
    }

    [Fact]
    public void Orbit_no_regex_escape() =>
        Assert.Equal(new Orbit(new Word("COM"), new Word("B")), "COM)B".Parse<Orbit>());

    [Fact]
    public void Range_dash() =>
        Assert.Equal(new Range(10, 25), "10-25".Parse<Range>());

    [Fact]
    public void Card_soft_ws_and_two_int_lists()
    {
        var card = "Card  1: 41 48 83 86 17 | 83 86  6 31 17  9 48 53".Parse<Card>();
        Assert.Equal(1, card.Id);
        Assert.Equal([41, 48, 83, 86, 17], card.Win);
        Assert.Equal([83, 86, 6, 31, 17, 9, 48, 53], card.You);
    }

    [Fact]
    public void Csv_strict_comma()
    {
        Assert.Equal([1, 2, 3], "1,2,3".Parse<Csv>().Vals);
        Assert.True("1,,3".ParseOrError<Csv>().IsErr);
    }

    [Fact]
    public void MapHeader_embedded_literals() =>
        Assert.Equal(
            new MapHeader(new Word("seed"), new Word("soil")),
            "seed-to-soil map:".Parse<MapHeader>());

    [Fact]
    public void Literal_braces()
    {
        Assert.Equal(new Braced(42), "{42}".Parse<Braced>());
    }

    [Fact]
    public void List_game_via_layer1()
    {
        var input = """
            Game 1: 3 blue, 4 red; 1 red, 2 green
            Game 2: 1 blue, 2 green
            """;
        var games = input.Parse<List<Game>>();
        Assert.Equal([1, 2], games.Select(g => g.Id));
    }

    [Fact]
    public void Field_error_path_includes_name()
    {
        var err = "xx blue".ParseOrError<Cube>().ErrorOrNull();
        Assert.NotNull(err);
        Assert.Contains("Cnt", err!.Path, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Single_field_record_without_fmt() =>
        Assert.Equal(new Wrap(42), "42".Parse<Wrap>());

    [Fact]
    public void Blank_line_collection()
    {
        var two = "A: 1\nB: 2\n\nA: 3\nB: 4".Parse<Recs>();
        Assert.Equal([new Rec(1, 2), new Rec(3, 4)], two.Items);
        Assert.Equal([new Rec(1, 2)], "A: 1\nB: 2".Parse<Recs>().Items);
    }

    [Fmt("{maze}\n\n{path:glued}")]
    public sealed record DirPath(Word Maze, Dir[] Path);

    [Fmt("{path:glued}")]
    public sealed record Moves(List<Dir> Path);

    [Fmt("{rows:\n}")]
    public sealed record Sheet(List<Line> Rows);

    [Fmt("{dir}{count}")]
    public sealed record Seg(Dir Dir, int Count);

    [Fmt("x~~{n}")]
    public sealed record Tilde(int N);

    [Fmt("{label} {path:glued}")]
    public sealed record CharsPath(Word Label, char[] Path);

    [Fmt("maze:\n\n{grid}")]
    public sealed record Maze(Grid<char> Grid);

    [Fact]
    public void Glued_dirs_skip_newlines()
    {
        var dirs = "ab\n\n<v\n>>".Parse<DirPath>();
        Assert.Equal([Dir.W, Dir.S, Dir.E, Dir.E], dirs.Path);
    }

    [Fact]
    public void Glued_dirs_reject_unknown()
    {
        var err = "^X>".ParseOrError<Moves>().ErrorOrNull();
        Assert.NotNull(err);
        Assert.Contains("direction", err!.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(2, err.Col);
    }

    [Fact]
    public void Glued_chars_after_label()
    {
        var chars = "go <v\n>>".Parse<CharsPath>();
        Assert.Equal("go", chars.Label.Value);
        Assert.Equal(['<', 'v', '>', '>'], chars.Path);
    }

    [Fact]
    public void Rows_keep_line_trailing_spaces()
    {
        var sheet = "12 3\n 4 5\n+  *  ".Parse<Sheet>();
        Assert.Equal(["12 3", " 4 5", "+  *  "], sheet.Rows.Select(r => r.Value));

        var withBlank = "12 3\n\n 4 5".Parse<Sheet>();
        Assert.Equal(["12 3", "", " 4 5"], withBlank.Rows.Select(r => r.Value));
    }

    [Fact]
    public void Glued_dir_count()
    {
        Assert.Equal(new Seg(Dir.E, 8), "R8".Parse<Seg>());
        Assert.Equal(new Seg(Dir.N, 12), "U12".Parse<Seg>());
    }

    [Fact]
    public void Literal_tilde() =>
        Assert.Equal(new Tilde(7), "x~7".Parse<Tilde>());

    [Fact]
    public void Named_hws_spec_splits_spaces()
    {
        Assert.Equal([1, 2, 3], "1  2  3".Parse<HwsInts>().Xs);
    }

    [Fmt("{xs:hws}")]
    public sealed record HwsInts(List<int> Xs);

    [Fact]
    public void Grid_field_keeps_newlines_rejects_ragged()
    {
        var ok = "maze:\n\n#.#\n..#\n#..".Parse<Maze>();
        Assert.Equal(3, ok.Grid.Width);
        Assert.Equal(3, ok.Grid.Height);

        var ragged = "maze:\n\n#.#\n.#\n#..".ParseOrError<Maze>().ErrorOrNull();
        Assert.NotNull(ragged);
        Assert.Contains("ragged", ragged!.Message);
        Assert.Equal(4, ragged.Line);
    }

    [Fact]
    public void Two_section_explicit_specs()
    {
        var parsed = "1-2\n3-4\n\n10\n20".Parse<TwoSection>();
        Assert.Equal([new Range(1, 2), new Range(3, 4)], parsed.Ranges);
        Assert.Equal([10L, 20L], parsed.Ids);
    }

    [Fmt("{ranges:line}\n\n{ids:line}")]
    public sealed record TwoSection(List<Range> Ranges, List<long> Ids);

    [Fact]
    public void Case_insensitive_field_names() =>
        Assert.Equal(1, "Game 1: 1 blue".Parse<Game>().Id);

    [Fact]
    public void Enum_product_rewind()
    {
        Assert.Equal(new StepMove(5), "move 5".Parse<Move>());
        Assert.Equal(new FromTo(1, 2), "move from 1 to 2".Parse<Move>());
    }

    public abstract record Move;

    [Fmt("move from {a} to {b}")]
    public sealed record FromTo(int A, int B) : Move;

    [Fmt("move {x}")]
    public sealed record StepMove(int X) : Move;
}
