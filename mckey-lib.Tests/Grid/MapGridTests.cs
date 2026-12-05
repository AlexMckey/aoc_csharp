using McKeyLib.Geometry;
using McKeyLib.Grid;

namespace McKeyLib.Tests.Grid;

public class MapGridTests
{
    private static Pos P(int x, int y) => new(x, y);

    [Fact]
    public void Sparse_contains_vs_bounds()
    {
        var m = CharMapGrid.ParseSkipLines(["#.#", "..."], c => c == '.');
        Assert.Equal(2, m.Count);
        Assert.True(m.Contains(P(0, 0)));
        Assert.False(m.Contains(P(1, 0))); // hole
        Assert.True(m.Bounds.Contains(P(1, 0))); // still in envelope
        Assert.True(m.Bounds.Contains(P(2, 1)));
        Assert.False(m.Bounds.Contains(P(3, 0)));
    }

    [Fact]
    public void Insert_remove_expand_bounds()
    {
        var m = MapGrid<char>.Single(P(1, 1), 'A');
        m[P(2, 0)] = 'B';
        Assert.True(m.Bounds.Contains(P(1, 1)));
        Assert.True(m.Bounds.Contains(P(2, 0)));

        Assert.True(m.Remove(P(1, 1)));
        Assert.False(m.Contains(P(1, 1)));
        Assert.Equal(Box.Single(P(2, 0)), m.Bounds);
    }

    [Fact]
    public void Empty_is_fresh_instance()
    {
        var a = MapGrid<int>.Empty;
        a[P(0, 0)] = 1;
        var b = MapGrid<int>.Empty;
        Assert.True(b.IsEmpty);
        Assert.False(b.Contains(P(0, 0)));
    }

    [Fact]
    public void Translate_and_Merge()
    {
        var m = MapGrid<char>.Single(P(2, 0), 'B');
        var t = m.Translate(P(-2, 0));
        Assert.True(t.Contains(P(0, 0)));
        Assert.Equal('B', t[P(0, 0)]);

        var other = MapGrid<char>.Single(P(0, 0), 'Z');
        var u = t.Merge(other);
        Assert.Equal('Z', u[P(0, 0)]); // other wins
    }

    [Fact]
    public void ToGrid_and_FromGrid()
    {
        var m = CharMapGrid.ParseSkipLines(["#.", ".#"], c => c == '.');
        var g = m.ToGrid('.');
        Assert.Equal(2, g.Width);
        Assert.Equal('#', g[P(0, 0)]);
        Assert.Equal('.', g[P(1, 0)]);

        var back = MapGrid<char>.FromGrid(g, c => c == '#');
        Assert.Equal(2, back.Count);
        Assert.Equal(Box.FromSize(g.Width, g.Height), back.Bounds);
    }

    [Fact]
    public void Near_only_keys()
    {
        var m = MapGrid<char>.From(
        [
            (P(0, 0), '#'),
            (P(1, 0), '#'),
        ]);
        var n = m.Near(P(0, 0), Dirs.Axis).ToList();
        Assert.Equal([P(1, 0)], n); // only E is a key
    }

    [Fact]
    public void Ray_on_keys()
    {
        var m = MapGrid<char>.From(
        [
            (P(0, 0), 'a'),
            (P(1, 0), 'b'),
            (P(2, 0), 'c'),
        ]);
        // one hop = p + d, then Contains (key present; no MapGrid.Step)
        Assert.True(m.Contains(P(0, 0) + Dir.E));
        Assert.False(m.Contains(P(0, 0) + Dir.S));

        var ray = m.Ray(P(0, 0), Dir.E).Select(t => t.Value).ToList();
        Assert.Equal(['a', 'b', 'c'], ray);
    }

    [Fact]
    public void Clone_independent()
    {
        var a = MapGrid<int>.Single(P(0, 0), 1);
        var b = a.Clone();
        b[P(0, 0)] = 9;
        b[P(1, 0)] = 2;
        Assert.Equal(1, a[P(0, 0)]);
        Assert.False(a.Contains(P(1, 0)));
    }

    [Fact]
    public void Find_and_CountWhere()
    {
        var m = MapGrid<char>.From(
        [
            (P(0, 0), '#'),
            (P(2, 1), '#'),
            (P(1, 0), '.'),
        ]);
        Assert.Equal(2, m.CountWhere(c => c == '#'));
        Assert.NotNull(m.Find('#'));
        Assert.Equal(2, m.FindAll('#').Count());
    }

    [Fact]
    public void From_with_explicit_bounds()
    {
        var cells = new Dictionary<Pos, char> { [P(0, 0)] = '#' };
        var bounds = Box.FromSize(3, 2);
        var m = MapGrid<char>.From(cells, bounds);
        Assert.Equal(bounds, m.Bounds);
        Assert.True(m.Bounds.Contains(P(2, 1)));
        Assert.False(m.Contains(P(2, 1)));
    }

    [Fact]
    public void ParseSkip_default_skips_dot_and_space()
    {
        var m = CharMapGrid.ParseSkip("#.#\n...");
        Assert.Equal(2, m.Count);
        Assert.Equal(Box.FromSize(3, 2), m.Bounds);
    }

    [Fact]
    public void Negative_coords_expand_bounds()
    {
        var m = MapGrid<char>.Empty;
        m[P(-3, 2)] = '#';
        Assert.True(m.Contains(P(-3, 2)));
        Assert.Equal(P(-3, 2), m.Bounds.Min);
        Assert.Equal(P(-3, 2), m.Bounds.Max);
        m[P(1, 0)] = 'A';
        Assert.Equal(P(-3, 0), m.Bounds.Min);
        Assert.Equal(P(1, 2), m.Bounds.Max);
    }
}
