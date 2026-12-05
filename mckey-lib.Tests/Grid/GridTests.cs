using McKeyLib.Geometry;
using McKeyLib.Grid;

namespace McKeyLib.Tests.Grid;

public class GridTests
{
    private static Pos P(int x, int y) => new(x, y);

    [Fact]
    public void Fill_and_indexer()
    {
        var g = Grid<int>.Fill(3, 2, 7);
        Assert.Equal(3, g.Width);
        Assert.Equal(2, g.Height);
        Assert.Equal(6, g.Area);
        Assert.Equal(7, g[P(0, 0)]);
        Assert.Equal(7, g[P(2, 1)]);
        g[P(1, 0)] = 9;
        Assert.Equal(9, g[P(1, 0)]);
    }

    [Fact]
    public void Contains_is_geometric()
    {
        var g = Grid<char>.Fill(2, 2, '.');
        Assert.True(g.Contains(P(0, 0)));
        Assert.True(g.Contains(P(1, 1)));
        Assert.False(g.Contains(P(2, 0)));
        Assert.False(g.Contains(P(-1, 0)));
    }

    [Fact]
    public void Indexer_oob_throws()
    {
        var g = Grid<int>.Fill(1, 1, 0);
        Assert.Throws<ArgumentOutOfRangeException>(() => _ = g[P(1, 0)]);
        Assert.Throws<ArgumentOutOfRangeException>(() => g[P(0, 1)] = 1);
    }

    [Fact]
    public void FillWith_and_FromRows()
    {
        var g = Grid<int>.FillWith(2, 2, p => p.X + 10 * p.Y);
        Assert.Equal(0, g[P(0, 0)]);
        Assert.Equal(1, g[P(1, 0)]);
        Assert.Equal(10, g[P(0, 1)]);
        Assert.Equal(11, g[P(1, 1)]);

        var fromRows = Grid<char>.FromRows(
        [
            ['a', 'b'],
            ['c', 'd'],
        ]);
        Assert.Equal('a', fromRows[P(0, 0)]);
        Assert.Equal('d', fromRows[P(1, 1)]);
    }

    [Fact]
    public void FromRows_unequal_throws()
    {
        Assert.Throws<ArgumentException>(() =>
            Grid<int>.FromRows(
            [
                [1, 2],
                [3],
            ]));
    }

    [Fact]
    public void Parse_char_grid()
    {
        var g = CharGrid.Parse("""
            #.
            .#
            """);
        // Depending on line endings / indent — use ParseLines for control
        g = CharGrid.ParseLines(["#.", ".#"]);
        Assert.Equal(2, g.Width);
        Assert.Equal(2, g.Height);
        Assert.Equal('#', g[P(0, 0)]);
        Assert.Equal('.', g[P(1, 0)]);
        Assert.Equal('.', g[P(0, 1)]);
        Assert.Equal('#', g[P(1, 1)]);
        Assert.Equal("#." + Environment.NewLine + ".#", g.Render());
    }

    [Fact]
    public void Clone_is_independent()
    {
        var a = Grid<int>.Fill(2, 1, 1);
        var b = a.Clone();
        b[P(0, 0)] = 5;
        Assert.Equal(1, a[P(0, 0)]);
        Assert.Equal(5, b[P(0, 0)]);
    }

    [Fact]
    public void Find_FindAll_Count()
    {
        var g = CharGrid.ParseLines(["#.#", "..."]);
        Assert.Equal(P(0, 0), g.Find('#'));
        Assert.Equal([P(0, 0), P(2, 0)], g.FindAll('#').ToList());
        Assert.Equal(2, g.Count('#'));
        Assert.Equal(4, g.Count(c => c == '.'));
    }

    [Fact]
    public void Near_clips_and_filters()
    {
        var g = CharGrid.ParseLines(["...", ".#.", "..."]);
        var center = P(1, 1);
        var open = g.Near(center, Dirs.Axis, static (_, c) => c != '#').ToList();
        // center is #; neighbors N E S W are all '.'
        Assert.Equal(4, open.Count);
        Assert.All(open, p => Assert.Equal('.', g[p]));

        var fromHash = g.Near(P(0, 0), Dirs.Axis).ToList();
        Assert.Equal([P(1, 0), P(0, 1)], fromHash); // E, S only (N/W OOB)
    }

    [Fact]
    public void Ray()
    {
        var g = CharGrid.ParseLines(["abc", "def"]);

        var ray = g.Ray(P(0, 0), Dir.E).Select(t => t.Value).ToList();
        Assert.Equal(['a', 'b', 'c'], ray);

        var down = g.Ray(P(1, 0), Dir.S).Select(t => t.Value).ToList();
        Assert.Equal(['b', 'e'], down);

        // one hop = p + d, then Contains / TryGet (no Grid.Step)
        Assert.True(g.Contains(P(0, 0) + Dir.E));
        Assert.False(g.Contains(P(0, 0) + Dir.N));
    }

    [Fact]
    public void IndexOf_PosAt_AsSpan()
    {
        var g = Grid<int>.FillWith(3, 2, p => p.X + p.Y);
        Assert.Equal(4, g.IndexOf(P(1, 1))); // 1 + 1*3
        Assert.Equal(P(1, 1), g.PosAt(4));
        Assert.Equal(-1, g.IndexOf(P(9, 9)));
        Assert.Equal(6, g.AsSpan().Length);
    }

    [Fact]
    public void Map_and_enumerate()
    {
        var g = Grid<int>.Fill(2, 1, 3);
        var h = g.Map(x => x * 2);
        Assert.Equal(6, h[P(0, 0)]);
        Assert.Equal([(P(0, 0), 3), (P(1, 0), 3)], g.ToList());
    }

    [Fact]
    public void Bounds_and_row()
    {
        var g = CharGrid.ParseLines(["ab", "cd"]);
        Assert.Equal(Box.FromSize(2, 2), g.Bounds);
        Assert.True(g.Row(1).SequenceEqual(['c', 'd']));
    }
}
