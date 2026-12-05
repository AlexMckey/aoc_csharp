using McKeyLib.Traverse;

namespace McKeyLib.Tests.Traverse;

public class PathResultTests
{
    private static PathResult<int> LineResult()
    {
        // 0 -> 1 -> 2 -> 3
        var dist = new Dictionary<int, long> { [0] = 0, [1] = 1, [2] = 2, [3] = 3 };
        var prev = new Dictionary<int, int> { [1] = 0, [2] = 1, [3] = 2 };
        return PathResult<int>.Hit(3, dist, prev);
    }

    [Fact]
    public void PathTo_start_and_goal()
    {
        var r = LineResult();
        Assert.True(r.Found);
        Assert.Equal(3, r.Goal);
        Assert.Equal([0], r.PathTo(0));
        Assert.Equal([0, 1, 2, 3], r.PathTo(3));
        Assert.Equal([0, 1, 2, 3], r.PathToGoal());
        Assert.Equal(3, r.DistanceTo(3));
        Assert.Null(r.DistanceTo(9));
        Assert.Null(r.PathTo(9));
    }

    [Fact]
    public void PathWithCosts()
    {
        var r = LineResult();
        Assert.Equal([(0, 0L), (1, 1L), (2, 2L)], r.PathWithCosts(2));
        Assert.Equal([(0, 0L), (1, 1L), (2, 2L), (3, 3L)], r.PathWithCostsToGoal());
    }

    [Fact]
    public void Full_flood_has_no_goal()
    {
        var r = PathResult<int>.Miss(
            new Dictionary<int, long> { [0] = 0 },
            new Dictionary<int, int>());
        Assert.False(r.Found);
        Assert.False(r.TryGetGoal(out _));
        Assert.Null(r.PathToGoal());
        Assert.Throws<InvalidOperationException>(() => _ = r.Goal);
    }
}
