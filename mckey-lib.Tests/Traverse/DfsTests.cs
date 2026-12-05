using McKeyLib.Traverse;

namespace McKeyLib.Tests.Traverse;

public class DfsTests
{
    [Fact]
    public void Discover_visits_reachable()
    {
        Neighbors<int> n = x => x switch
        {
            0 => [1, 2],
            1 => [3],
            _ => [],
        };
        var r = Dfs.Discover(0, n);
        Assert.False(r.Found);
        Assert.Equal(4, r.Dist.Count);
        Assert.Equal(0, r.DistanceTo(0));
    }

    [Fact]
    public void Discover_early_stop()
    {
        Neighbors<int> n = x => x == 0 ? [1, 2] : [];
        var r = Dfs.Discover(0, n, isGoal: x => x == 2);
        Assert.True(r.Found);
        Assert.Equal(2, r.Goal);
    }

    [Fact]
    public void FindAllSimplePathsTo()
    {
        // 0 -> 1 -> 3
        // 0 -> 2 -> 3
        // 0 -> 3
        Neighbors<int> n = x => x switch
        {
            0 => [1, 2, 3],
            1 => [3],
            2 => [3],
            _ => [],
        };
        var paths = Dfs.FindAllSimplePathsTo(0, 3, n);
        Assert.Equal(3, paths.Count);
        Assert.Contains(paths, p => p.SequenceEqual([0, 3]));
        Assert.Contains(paths, p => p.SequenceEqual([0, 1, 3]));
        Assert.Contains(paths, p => p.SequenceEqual([0, 2, 3]));
    }

    [Fact]
    public void FindAllSimplePaths_maxDepth()
    {
        Neighbors<int> n = x => x switch
        {
            0 => [1],
            1 => [2],
            _ => [],
        };
        var deep = Dfs.FindAllSimplePathsTo(0, 2, n, maxDepth: 2);
        Assert.Single(deep);
        var shallow = Dfs.FindAllSimplePathsTo(0, 2, n, maxDepth: 1);
        Assert.Empty(shallow);
    }
}
