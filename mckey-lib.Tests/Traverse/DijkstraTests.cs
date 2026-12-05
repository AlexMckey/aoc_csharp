using McKeyLib.Geometry;
using McKeyLib.Grid;
using McKeyLib.Traverse;

namespace McKeyLib.Tests.Traverse;

public class DijkstraTests
{
    [Fact]
    public void Search_weighted_path()
    {
        // 0 --1--> 1 --2--> 2
        NeighborsWithCost<int> edges = n => n switch
        {
            0 => [(1, 1L)],
            1 => [(2, 2L)],
            _ => [],
        };
        var r = Dijkstra.Search(0, edges, 2);
        Assert.Equal(3, r.DistanceTo(2));
        Assert.Equal([0, 1, 2], r.PathTo(2));
    }

    [Fact]
    public void Search_prefers_cheaper_route()
    {
        // 0 -10-> 2
        // 0 -1-> 1 -1-> 2
        NeighborsWithCost<int> edges = n => n switch
        {
            0 => [(2, 10L), (1, 1L)],
            1 => [(2, 1L)],
            _ => [],
        };
        var r = Dijkstra.Search(0, edges, 2);
        Assert.Equal(2, r.DistanceTo(2));
        Assert.Equal([0, 1, 2], r.PathTo(2));
    }

    [Fact]
    public void Search_negative_weight_throws()
    {
        NeighborsWithCost<int> bad = _ => [(1, -1L)];
        Assert.Throws<ArgumentOutOfRangeException>(() => Dijkstra.Search(0, bad, 1));
    }

    [Fact]
    public void AStar_unit_weights_matches_dijkstra()
    {
        var g = CharGrid.ParseLines(["S..", ".#.", "..E"]);
        var start = g.Find('S')!.Value;
        var end = g.Find('E')!.Value;
        NeighborsWithCost<Pos> w = p =>
            g.Near(p, Dirs.Axis, static (_, c) => c != '#').Select(n => (n, 1L));

        var d = Dijkstra.Search(start, w, end);
        var a = AStar.Search(start, w, heuristic: p => p.Manhattan(end), end);
        Assert.Equal(d.DistanceTo(end), a.DistanceTo(end));
        Assert.Equal(d.PathTo(end), a.PathTo(end));
    }

    [Fact]
    public void AStar_negative_throws()
    {
        NeighborsWithCost<int> bad = _ => [(1, -1L)];
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            AStar.Search(0, bad, _ => 0, 1));
    }
}
