using McKeyLib.Collections;

namespace McKeyLib.Tests.Collections;

public class TupleCreateTests
{
    private sealed record Point(int X, int Y);
    private sealed record Triple(int A, string B, long C);
    private readonly record struct Data(List<long> Left, List<long> Right);

    [Fact]
    public void Create_pair_record()
    {
        var p = (3, 7).Create<Point>();
        Assert.Equal(new Point(3, 7), p);
    }

    [Fact]
    public void Create_triple()
    {
        var t = (1, "x", 9L).Create<Triple>();
        Assert.Equal(new Triple(1, "x", 9L), t);
    }

    [Fact]
    public void Create_data_from_lists()
    {
        var left = new List<long> { 1, 2 };
        var right = new List<long> { 3, 4 };
        var data = (left, right).Create<Data>();
        Assert.Same(left, data.Left);
        Assert.Same(right, data.Right);
    }

    [Fact]
    public void Create_wrong_arity_throws()
    {
        Assert.Throws<InvalidOperationException>(() => (1, 2, 3).Create<Point>());
    }
}
