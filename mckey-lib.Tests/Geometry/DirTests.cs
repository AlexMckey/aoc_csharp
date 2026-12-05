using McKeyLib.Geometry;

namespace McKeyLib.Tests.Geometry;

public class DirTests
{
    [Fact]
    public void Offsets_unit_and_y_down()
    {
        Assert.Equal(new Pos(0, -1), Dir.N.Offset());
        Assert.Equal(new Pos(1, 0), Dir.E.Offset());
        Assert.Equal(new Pos(0, 1), Dir.S.Offset());
        Assert.Equal(new Pos(-1, 0), Dir.W.Offset());
        Assert.Equal(new Pos(1, -1), Dir.NE.Offset());
        Assert.Equal(new Pos(1, 1), Dir.SE.Offset());
        Assert.Equal(new Pos(-1, 1), Dir.SW.Offset());
        Assert.Equal(new Pos(-1, -1), Dir.NW.Offset());

        foreach (var d in Dirs.All8)
        {
            var o = d.Offset();
            Assert.True(Math.Abs(o.X) <= 1 && Math.Abs(o.Y) <= 1);
            Assert.NotEqual(Pos.Zero, o);
        }
    }

    [Fact]
    public void Axis_Diag_All8_consistency()
    {
        Assert.Equal([Dir.N, Dir.E, Dir.S, Dir.W], Dirs.Axis);
        Assert.Equal([Dir.NE, Dir.SE, Dir.SW, Dir.NW], Dirs.Diag);
        Assert.Equal(8, Dirs.All8.Length);

        foreach (var d in Dirs.Axis)
        {
            Assert.True(d.IsAxis());
            Assert.False(d.IsDiag());
        }

        foreach (var d in Dirs.Diag)
        {
            Assert.True(d.IsDiag());
            Assert.False(d.IsAxis());
        }
    }

    [Fact]
    public void Index_roundtrip()
    {
        for (var i = 0; i < 8; i++)
        {
            var d = Dirs.All8[i];
            Assert.Equal(i, d.Index());
            Assert.Equal(d, DirExtensions.FromIndex(i));
        }

        Assert.Equal(0, (int)Dir.N);
        Assert.Equal(Dir.N, DirExtensions.FromIndex(8));
        Assert.Equal(Dir.NE, DirExtensions.FromIndex(9));
        Assert.Equal(Dir.NW, DirExtensions.FromIndex(-1));
    }

    [Fact]
    public void Ring_rotations()
    {
        Assert.Equal(Dir.NE, Dir.N.RotR45());
        Assert.Equal(Dir.E, Dir.N.RotR());
        Assert.Equal(Dir.W, Dir.N.RotL());
        Assert.Equal(Dir.S, Dir.N.Flip());
        Assert.Equal(Dir.SE, Dir.NE.RotR());
        Assert.Equal(Dir.NW, Dir.NE.RotL());

        var d = Dir.N;
        for (var i = 0; i < 8; i++)
            d = d.RotR45();
        Assert.Equal(Dir.N, d);

        Assert.Equal(Dir.E, Dir.N.RotR(1));
        Assert.Equal(Dir.S, Dir.N.RotR(2));
        Assert.Equal(Dir.W, Dir.N.RotL(1));
        Assert.Equal(Dir.W, Dir.N.RotR(-1));
        Assert.Equal(Dir.S, Dir.E.RotL(-1)); // -1 ≡ 3 left from E → S
    }

    [Fact]
    public void RotateSteps_negative()
    {
        Assert.Equal(Dir.NW, Dir.N.RotateSteps(-1));
        Assert.Equal(Dir.N, Dir.N.RotateSteps(8));
        Assert.Equal(Dir.N, Dir.N.RotateSteps(-8));
    }

    [Fact]
    public void FromChar_and_arrows()
    {
        Assert.True(DirExtensions.TryFromChar('^', out var n));
        Assert.Equal(Dir.N, n);
        Assert.True(DirExtensions.TryFromChar('>', out var e));
        Assert.Equal(Dir.E, e);
        Assert.True(DirExtensions.TryFromChar('v', out var s));
        Assert.Equal(Dir.S, s);
        Assert.True(DirExtensions.TryFromChar('<', out var w));
        Assert.Equal(Dir.W, w);
        Assert.True(DirExtensions.TryFromChar('U', out _));
        Assert.True(DirExtensions.TryFromChar('R', out _));
        Assert.True(DirExtensions.TryFromChar('D', out _));
        Assert.True(DirExtensions.TryFromChar('L', out _));
        Assert.True(DirExtensions.TryFromChar('N', out _));
        Assert.True(DirExtensions.TryFromChar('E', out _));
        Assert.False(DirExtensions.TryFromChar('x', out _));

        Assert.Equal('^', Dir.N.ToArrowChar());
        Assert.Null(Dir.NE.ToArrowChar());

        Assert.True(DirExtensions.TryParse("^", out var pn));
        Assert.Equal(Dir.N, pn);
        Assert.True(DirExtensions.TryParse("  > ", out var pe));
        Assert.Equal(Dir.E, pe);
        Assert.False(DirExtensions.TryParse("", out _));
        Assert.False(DirExtensions.TryParse("NE", out _)); // single char only
    }

    [Fact]
    public void FromDelta_and_Between()
    {
        Assert.True(DirExtensions.TryFromDelta(new Pos(0, -1), out var n));
        Assert.Equal(Dir.N, n);
        Assert.True(DirExtensions.TryFromDelta(new Pos(5, 0), out var e));
        Assert.Equal(Dir.E, e);
        Assert.True(DirExtensions.TryFromDelta(new Pos(3, 3), out var se));
        Assert.Equal(Dir.SE, se);
        Assert.False(DirExtensions.TryFromDelta(Pos.Zero, out _));

        Assert.True(DirExtensions.TryBetween(new Pos(1, 1), new Pos(4, 1), out var be));
        Assert.Equal(Dir.E, be);
        Assert.False(DirExtensions.TryBetween(Pos.Zero, Pos.Zero, out _));
    }

    [Fact]
    public void Short_string()
    {
        Assert.Equal("N", Dir.N.ToShortString());
        Assert.Equal("NE", Dir.NE.ToShortString());
    }

    [Fact]
    public void No_stand_in_All8()
    {
        Assert.DoesNotContain(Pos.Zero, Dirs.All8.Select(d => d.Offset()));
    }
}
