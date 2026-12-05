using McKeyLib.Geometry;

namespace McKeyLib.Tests.Geometry;

public class PosTests
{
    private static Pos P(int x, int y) => new(x, y);

    [Fact]
    public void Zero_and_components()
    {
        Assert.Equal(P(0, 0), Pos.Zero);
        Assert.Equal(3, P(3, -2).X);
        Assert.Equal(-2, P(3, -2).Y);
    }

    [Fact]
    public void Abs_Sign_Swap_Min_Max()
    {
        Assert.Equal(P(3, 2), P(-3, 2).Abs());
        Assert.Equal(P(-1, 0), P(-3, 0).Sign());
        Assert.Equal(P(0, 1), P(0, 5).Sign());
        Assert.Equal(P(-1, 4), P(4, -1).Swap());
        Assert.Equal(P(1, 2), P(1, 5).Min(P(3, 2)));
        Assert.Equal(P(3, 5), P(1, 5).Max(P(3, 2)));
    }

    [Fact]
    public void Arithmetic()
    {
        Assert.Equal(P(4, 1), P(1, 2) + P(3, -1));
        Assert.Equal(P(-2, 3), P(1, 2) - P(3, -1));
        Assert.Equal(P(-1, 2), -P(1, -2));
        Assert.Equal(P(8, -12), P(2, -3) * 4);
        Assert.Equal(P(8, -12), 4 * P(2, -3));
        Assert.Equal(P(3, -4), P(7, -8) / 2);
    }

    [Fact]
    public void Div_by_zero_throws()
    {
        Assert.Throws<DivideByZeroException>(() => _ = P(1, 1) / 0);
    }

    [Fact]
    public void Manhattan_Chebyshev_DistSq()
    {
        Assert.Equal(7, P(0, 0).Manhattan(P(3, 4)));
        Assert.Equal(7, P(3, 4).Manhattan());
        Assert.Equal(4, P(0, 0).Chebyshev(P(3, 4)));
        Assert.Equal(0, P(1, 1).Chebyshev(P(1, 1)));
        Assert.Equal(25, P(0, 0).DistSq(P(3, 4)));
    }

    [Fact]
    public void Manhattan_extreme_no_overflow()
    {
        var a = P(int.MaxValue, int.MaxValue);
        var b = P(int.MinValue, int.MinValue);
        _ = a.Manhattan(b);
        _ = a.Chebyshev(b);
        _ = a.DistSq(b);
    }

    [Fact]
    public void Dot_and_Cross()
    {
        Assert.Equal(2 * 4 + 3 * 5, P(2, 3).Dot(P(4, 5)));
        Assert.Equal(2 * 5 - 3 * 4, P(2, 3).Cross(P(4, 5)));
    }

    [Fact]
    public void Rot_grid_y_down()
    {
        // N-like (0,-1): RotR → E (1,0), RotL → W (-1,0)
        Assert.Equal(P(1, 0), P(0, -1).RotR());
        Assert.Equal(P(-1, 0), P(0, -1).RotL());
        Assert.Equal(P(5, -3), P(3, 5).RotL());
        Assert.Equal(P(-5, 3), P(3, 5).RotR());
        Assert.Equal(P(-3, -5), P(3, 5).Flip());
    }

    [Fact]
    public void Rot_n_mod4()
    {
        var v = P(2, 1);
        Assert.Equal(v, v.RotL(0));
        Assert.Equal(v.RotL(), v.RotL(1));
        Assert.Equal(v.Flip(), v.RotL(2));
        Assert.Equal(v.RotR(), v.RotL(3));
        Assert.Equal(v, v.RotL(4));
        Assert.Equal(v.RotR(), v.RotL(-1)); // -1 ≡ 3 (mod 4)

        Assert.Equal(v.RotR(), v.RotR(1));
        Assert.Equal(v.Flip(), v.RotR(2));
        Assert.Equal(v.RotL(), v.RotR(-1));
    }

    [Fact]
    public void Dir_offset_rot_matches_pos_formula()
    {
        foreach (var d in Dirs.All8)
        {
            var o = d.Offset();
            Assert.True(DirExtensions.TryFromDelta(o.RotR(), out var rr));
            Assert.Equal(d.RotR(), rr);
            Assert.True(DirExtensions.TryFromDelta(o.RotL(), out var rl));
            Assert.Equal(d.RotL(), rl);
            Assert.True(DirExtensions.TryFromDelta(o.Flip(), out var fl));
            Assert.Equal(d.Flip(), fl);
        }
    }

    [Fact]
    public void Wrap_torus()
    {
        var size = P(10, 7);
        Assert.Equal(P(9, 5), P(-1, 5).Wrap(size));
        Assert.Equal(P(0, 0), P(10, 0).Wrap(size));
        Assert.Equal(P(3, 6), P(3, -1).Wrap(size));
    }

    [Fact]
    public void Wrap_invalid_size_throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _ = P(1, 1).Wrap(P(0, 5)));
    }

    [Fact]
    public void InSize_half_open()
    {
        var size = P(3, 2);
        Assert.True(P(0, 0).InSize(size));
        Assert.True(P(2, 1).InSize(size));
        Assert.False(P(3, 0).InSize(size));
        Assert.False(P(0, 2).InSize(size));
        Assert.False(P(-1, 0).InSize(size));
    }

    [Fact]
    public void Add_sub_dir()
    {
        var start = P(2, 2);
        Assert.Equal(P(3, 2), start + Dir.E);
        Assert.Equal(P(2, 3), start - Dir.N); // minus N offset (0,-1) → +y
        Assert.Equal(P(1, 2), start + Dir.W);
    }

    [Fact]
    public void Pack_unpack_roundtrip()
    {
        foreach (var sample in new[] { P(0, 0), P(1, -1), P(-5, 9), P(int.MaxValue, int.MinValue) })
            Assert.Equal(sample, Pos.Unpack(sample.Pack()));
    }

    [Fact]
    public void Display_and_deconstruct()
    {
        Assert.Equal("(3,-1)", P(3, -1).ToString());
        var (x, y) = P(7, 8);
        Assert.Equal(7, x);
        Assert.Equal(8, y);
    }

    [Fact]
    public void Parse_formats()
    {
        Assert.Equal(P(1, 2), Pos.Parse("1,2"));
        Assert.Equal(P(1, 2), Pos.Parse("1;2"));
        Assert.Equal(P(1, 2), Pos.Parse("(1,2)"));
        Assert.Equal(P(1, 2), Pos.Parse("(1;2)"));
        Assert.Equal(P(-3, 4), Pos.Parse(" -3 , 4 "));
        Assert.False(Pos.TryParse("", out _));
        Assert.False(Pos.TryParse("1", out _));
        Assert.False(Pos.TryParse("a,b", out _));
        Assert.Throws<FormatException>(() => Pos.Parse("nope"));
    }

    [Fact]
    public void Equality_and_hashset()
    {
        var set = new HashSet<Pos> { P(1, 2) };
        Assert.Contains(P(1, 2), set);
        Assert.Equal(P(1, 2), P(1, 2));
        Assert.NotEqual(P(1, 2), P(2, 1));
    }
}
