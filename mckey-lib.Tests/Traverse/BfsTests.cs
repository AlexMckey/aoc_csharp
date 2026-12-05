using McKeyLib.Geometry;
using McKeyLib.Grid;
using McKeyLib.Traverse;

namespace McKeyLib.Tests.Traverse;

public class BfsTests
{
    private static Neighbors<int> Line(int max) =>
        n =>
        {
            var list = new List<int>();
            if (n + 1 <= max) list.Add(n + 1);
            if (n - 1 >= 0) list.Add(n - 1);
            return list;
        };

    [Fact]
    public void Search_finds_unweighted_path()
    {
        var r = Bfs.Search(0, Line(5), 4);
        Assert.True(r.Found);
        Assert.Equal(4, r.DistanceTo(4));
        Assert.Equal([0, 1, 2, 3, 4], r.PathTo(4));
    }

    [Fact]
    public void Search_start_equals_goal()
    {
        var r = Bfs.Search(0, Line(5), 0);
        Assert.Equal(0, r.DistanceTo(0));
        Assert.Equal([0], r.PathTo(0));
    }

    [Fact]
    public void Search_unreachable()
    {
        Neighbors<int> isolated = _ => [];
        var r = Bfs.Search(0, isolated, 1);
        Assert.False(r.Found);
        Assert.Null(r.DistanceTo(1));
        Assert.Null(r.PathTo(1));
    }

    [Fact]
    public void Search_full_flood()
    {
        var r = Bfs.Search(0, Line(3)); // no goal
        Assert.False(r.Found);
        Assert.Equal(4, r.Dist.Count);
        Assert.Equal(3, r.DistanceTo(3));
    }

    [Fact]
    public void Search_goal_by_distance()
    {
        var r = Bfs.Search(0, Line(10), (_, d) => d >= 3);
        Assert.True(r.Found);
        Assert.Equal(3, r.Goal);
        Assert.Equal(3, r.DistanceTo(r.Goal));
    }

    [Fact]
    public void SearchMulti_all_starts_dist_zero()
    {
        var r = Bfs.SearchMulti([0, 5], Line(5));
        Assert.Equal(0, r.DistanceTo(0));
        Assert.Equal(0, r.DistanceTo(5));
        Assert.Equal(1, r.DistanceTo(1));
        Assert.Equal(1, r.DistanceTo(4));
    }

    [Fact]
    public void Flood_reachable_set()
    {
        var set = Bfs.Flood(0, Line(2));
        Assert.Equal(new HashSet<int> { 0, 1, 2 }, set);
    }

    [Fact]
    public void CountShortestPaths_diamond()
    {
        // 0 -> 1 -> 3
        // 0 -> 2 -> 3
        Neighbors<int> diamond = n => n switch
        {
            0 => [1, 2],
            1 => [3],
            2 => [3],
            _ => [],
        };
        Assert.Equal(2, Bfs.CountShortestPaths(0, 3, diamond));
        Assert.Equal(1, Bfs.CountShortestPaths(0, 0, diamond));
        Assert.Equal(0, Bfs.CountShortestPaths(0, 9, diamond));
    }

    [Fact]
    public void AllShortestPaths_diamond()
    {
        Neighbors<int> diamond = n => n switch
        {
            0 => [1, 2],
            1 => [3],
            2 => [3],
            _ => [],
        };
        var paths = Bfs.AllShortestPaths(0, 3, diamond);
        Assert.Equal(2, paths.Count);
        Assert.Contains(paths, p => p.SequenceEqual([0, 1, 3]));
        Assert.Contains(paths, p => p.SequenceEqual([0, 2, 3]));
    }

    [Fact]
    public void Grid_maze_S_to_E()
    {
        var g = CharGrid.ParseLines(["S.#", "..E"]);
        var start = g.Find('S')!.Value;
        var end = g.Find('E')!.Value;
        Neighbors<Pos> open = p => g.Near(p, Dirs.Axis, static (_, c) => c != '#');

        var r = Bfs.Search(start, open, end);
        Assert.Equal(3, r.DistanceTo(end));
        Assert.Equal(5, Bfs.Flood(start, open).Count);
    }
}
