using McKeyLib.Geometry;

namespace McKeyLib.Tests.Geometry;

public class BoxTests
{
    private static Pos P(int x, int y) => new(x, y);
    private static Box R(int x0, int y0, int x1, int y1) => Box.Of(P(x0, y0), P(x1, y1));

    [Fact]
    public void Empty_canonical()
    {
        Assert.True(Box.Empty.IsEmpty);
        Assert.Equal(0, Box.Empty.Area);
        Assert.Equal(0, Box.Empty.Width);
        Assert.Equal(0, Box.Empty.Height);
        Assert.False(Box.Empty.Contains(P(0, 0)));
        Assert.False(Box.Empty.Contains(P(1, 1)));
        Assert.Equal("[]", Box.Empty.ToString());
    }

    [Fact]
    public void Of_normalizes_corners()
    {
        var a = Box.Of(P(3, 1), P(0, 4));
        Assert.Equal(P(0, 1), a.Min);
        Assert.Equal(P(3, 4), a.Max);
        Assert.False(a.IsEmpty);
    }

    [Fact]
    public void Single_and_FromOrigin()
    {
        Assert.Equal(1, Box.Single(P(2, 3)).Area);
        Assert.True(Box.Single(P(2, 3)).Contains(P(2, 3)));
        Assert.False(Box.Single(P(2, 3)).Contains(P(2, 4)));

        var o = Box.FromOrigin(P(2, 1));
        Assert.Equal(P(0, 0), o.Min);
        Assert.Equal(P(2, 1), o.Max);
        Assert.Equal(6, o.Area);
    }

    [Fact]
    public void FromSize_inclusive_cells()
    {
        // 3×2 grid → cells (0,0)..=(2,1)
        var g = Box.FromSize(3, 2);
        Assert.Equal(P(0, 0), g.Min);
        Assert.Equal(P(2, 1), g.Max);
        Assert.Equal(6, g.Area);
        Assert.True(g.Contains(P(2, 1)));
        Assert.False(g.Contains(P(3, 0)));
        Assert.False(g.Contains(P(0, 2)));

        Assert.True(Box.FromSize(0, 5).IsEmpty);
        Assert.True(Box.FromSize(5, 0).IsEmpty);
        Assert.True(Box.FromSize(-1, 2).IsEmpty);
        Assert.Equal(Box.Single(P(0, 0)), Box.FromSize(1, 1));
    }

    [Fact]
    public void Bounding()
    {
        Assert.True(Box.Bounding([]).IsEmpty);
        Assert.Equal(Box.Single(P(1, 1)), Box.Bounding([P(1, 1)]));
        var b = Box.Bounding([P(1, 5), P(3, 0), P(2, 2)]);
        Assert.Equal(P(1, 0), b.Min);
        Assert.Equal(P(3, 5), b.Max);
        Assert.Equal(b, new[] { P(1, 5), P(3, 0), P(2, 2) }.BoundingBox());
    }

    [Fact]
    public void Width_Height_Area_Dims()
    {
        var a = R(1, 2, 4, 5); // w=4, h=4
        Assert.Equal(4, a.Width);
        Assert.Equal(4, a.Height);
        Assert.Equal(16, a.Area);
        Assert.Equal(P(4, 4), a.Dims);
        Assert.True(a.IsNonEmpty);
    }

    [Fact]
    public void Contains_inclusive_edges()
    {
        var a = R(0, 0, 2, 2);
        Assert.True(a.Contains(P(0, 0)));
        Assert.True(a.Contains(P(2, 2)));
        Assert.True(a.Contains(P(1, 2)));
        Assert.False(a.Contains(P(3, 1)));
        Assert.False(a.Contains(P(-1, 0)));
        Assert.True(P(1, 1).In(a));
    }

    [Fact]
    public void Contains_box_and_empty_subset()
    {
        var outer = R(0, 0, 5, 5);
        var inner = R(1, 1, 2, 2);
        Assert.True(outer.Contains(inner));
        Assert.False(inner.Contains(outer));
        Assert.True(outer.Contains(Box.Empty)); // empty ⊆ anything
        Assert.False(Box.Empty.Contains(outer));
        Assert.True(Box.Empty.Contains(Box.Empty));
    }

    [Fact]
    public void Union()
    {
        Assert.Equal(Box.Empty, Box.Empty.Union(Box.Empty));
        var a = R(0, 0, 1, 1);
        Assert.Equal(a, Box.Empty.Union(a));
        Assert.Equal(a, a.Union(Box.Empty));

        var b = R(2, 3, 4, 5);
        var u = a.Union(b);
        Assert.Equal(P(0, 0), u.Min);
        Assert.Equal(P(4, 5), u.Max);
    }

    [Fact]
    public void Intersect()
    {
        var a = R(0, 0, 3, 3);
        var b = R(2, 2, 5, 5);
        var i = a.Intersect(b);
        Assert.Equal(R(2, 2, 3, 3), i);
        Assert.Equal(4, i.Area);

        Assert.True(a.Intersect(R(10, 10, 12, 12)).IsEmpty);
        Assert.True(Box.Empty.Intersect(a).IsEmpty);
        Assert.True(a.Intersect(Box.Empty).IsEmpty);
    }

    [Fact]
    public void ExpandToInclude()
    {
        Assert.Equal(Box.Single(P(3, 4)), Box.Empty.ExpandToInclude(P(3, 4)));
        var a = Box.Single(P(0, 0)).ExpandToInclude(P(2, 1));
        Assert.Equal(R(0, 0, 2, 1), a);
        Assert.Equal(a, a.ExpandToInclude(P(1, 0))); // already inside
    }

    [Fact]
    public void Inflate_Deflate()
    {
        var a = R(1, 1, 3, 3);
        Assert.Equal(R(0, 0, 4, 4), a.Inflate(1));
        Assert.Equal(Box.Single(P(2, 2)), a.Deflate(1));
        Assert.True(a.Deflate(2).IsEmpty);
        Assert.True(Box.Empty.Inflate(5).IsEmpty);
        Assert.True(Box.Empty.Deflate(1).IsEmpty);
    }

    [Fact]
    public void Inflate_negative_throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _ = R(0, 0, 1, 1).Inflate(-1));
    }

    [Fact]
    public void Deflate_negative_throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _ = R(0, 0, 1, 1).Deflate(-1));
    }

    [Fact]
    public void Corners_order()
    {
        var a = R(0, 0, 2, 3);
        Assert.Equal([P(0, 0), P(2, 0), P(2, 3), P(0, 3)], a.Corners());
        Assert.Empty(Box.Empty.Corners());
    }

    [Fact]
    public void Perimeter()
    {
        Assert.Equal(0, Box.Empty.Perimeter());
        Assert.Equal(1, Box.Single(P(0, 0)).Perimeter());
        Assert.Equal(3, R(0, 0, 2, 0).Perimeter()); // 1×3 row
        Assert.Equal(5, R(0, 0, 0, 4).Perimeter()); // 5×1 col
        Assert.Equal(8, R(0, 0, 2, 2).Perimeter()); // 3×3 boundary
        Assert.Equal(10, R(0, 0, 3, 2).Perimeter()); // 4×3: 2*(4+3)-4
    }

    [Fact]
    public void Display()
    {
        Assert.Equal("[]", Box.Empty.ToString());
        Assert.Equal("[(1,2):(3,4)]", R(1, 2, 3, 4).ToString());
    }

    [Fact]
    public void Positions_row_major_and_count()
    {
        var a = R(1, 2, 2, 3); // 2×2
        var cells = a.Positions().ToList();
        Assert.Equal([P(1, 2), P(2, 2), P(1, 3), P(2, 3)], cells);
        Assert.Equal(a.Area, a.Count());
        Assert.Empty(Box.Empty.Positions());
        Assert.Equal([P(5, 5)], Box.Single(P(5, 5)).Positions().ToList());
    }

    [Fact]
    public void EdgePositions_no_interior_duplicates()
    {
        var a = R(0, 0, 2, 2); // 3×3
        var edge = a.EdgePositions().ToList();
        Assert.Equal(a.Perimeter(), edge.Count);
        var set = edge.ToHashSet();
        Assert.Equal(edge.Count, set.Count); // no duplicate corners
        Assert.DoesNotContain(P(1, 1), set); // interior excluded
        Assert.Contains(P(0, 0), set);
        Assert.Contains(P(1, 0), set);
        Assert.Contains(P(2, 1), set);

        Assert.Empty(Box.Empty.EdgePositions());
        Assert.Equal([P(0, 0)], Box.Single(P(0, 0)).EdgePositions().ToList());
    }

    [Fact]
    public void EdgePositions_matches_perimeter_for_rectangles()
    {
        foreach (var (w, h) in new[] { (1, 1), (1, 5), (5, 1), (2, 2), (4, 3), (10, 7) })
        {
            var box = Box.FromSize(w, h);
            Assert.Equal(box.Perimeter(), box.EdgePositions().Count());
        }
    }

    [Fact]
    public void Arbitrary_empty_is_empty()
    {
        var weird = new Box(P(5, 0), P(1, 10));
        Assert.True(weird.IsEmpty);
        Assert.Equal(0, weird.Area);
        Assert.False(weird.Contains(P(3, 5)));
        Assert.Equal(R(0, 0, 1, 1), weird.Union(R(0, 0, 1, 1)));
    }
}
