using McKeyLib.Geometry;

namespace McKeyLib.Tests.Geometry;

public class WalkerTests
{
    private static Walker W(int x, int y, Dir d) => new(new Pos(x, y), d);

    [Fact]
    public void Step_and_Peek()
    {
        var a = W(2, 2, Dir.E);
        Assert.Equal(new Pos(3, 2), a.Peek());
        Assert.Equal(W(3, 2, Dir.E), a.Step());
        Assert.Equal(new Pos(2, 2), a.Pos); // immutable original
    }

    [Fact]
    public void Fwd()
    {
        Assert.Equal(W(0, 0, Dir.S), W(0, 0, Dir.S).Fwd(0));
        Assert.Equal(W(0, 3, Dir.S), W(0, 0, Dir.S).Fwd(3));
        Assert.Equal(W(-1, -1, Dir.NW), W(1, 1, Dir.NW).Fwd(2));
    }

    [Fact]
    public void Fwd_negative_throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _ = W(0, 0, Dir.N).Fwd(-1));
    }

    [Fact]
    public void Turns()
    {
        var a = W(5, 5, Dir.N);
        Assert.Equal(Dir.E, a.TurnR().Dir);
        Assert.Equal(Dir.W, a.TurnL().Dir);
        Assert.Equal(Dir.S, a.TurnAround().Dir);
        Assert.Equal(a.Pos, a.TurnR().Pos);
    }

    [Fact]
    public void Turn_then_step_guard_style()
    {
        var a = W(0, 0, Dir.N).TurnR().Step();
        Assert.Equal(W(1, 0, Dir.E), a);
    }

    [Fact]
    public void WalkWhile_excludes_start()
    {
        var start = W(0, 0, Dir.E);
        var path = start.WalkWhile(g => g.Pos.X < 3).Select(g => g.Pos).ToList();
        Assert.Equal([new Pos(1, 0), new Pos(2, 0)], path);
    }

    [Fact]
    public void WalkWhile_empty_if_first_fails()
    {
        var start = W(0, 0, Dir.E);
        Assert.Empty(start.WalkWhile(_ => false));
    }

    [Fact]
    public void WalkWhile_stops_before_failing_cell()
    {
        var start = W(0, 0, Dir.E);
        var xs = start.WalkWhile(g => g.Pos.X <= 2).Select(g => g.Pos.X).ToList();
        Assert.Equal([1, 2], xs);
    }

    [Fact]
    public void HashSet_loop_detection()
    {
        var seen = new HashSet<Walker>();
        var a = W(0, 0, Dir.N);
        Assert.True(seen.Add(a));
        Assert.False(seen.Add(a));
        Assert.True(seen.Add(a.Step()));
    }
}
