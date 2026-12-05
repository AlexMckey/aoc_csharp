using McKeyLib.Geometry;
using McKeyLib.Traverse;

namespace McKeyLib.Tests.Traverse;

public class ComponentsTests
{
    [Fact]
    public void Find_two_regions()
    {
        // two islands of points
        var cells = new HashSet<Pos>
        {
            new(0, 0), new(1, 0),
            new(5, 5), new(6, 5), new(5, 6),
        };
        Neighbors<Pos> n = p =>
            Dirs.Axis.Select(d => p + d).Where(cells.Contains);

        var comps = Components.Find(cells, n);
        Assert.Equal(2, comps.Count);
        Assert.Contains(comps, c => c.Count == 2);
        Assert.Contains(comps, c => c.Count == 3);
    }

    [Fact]
    public void Find_singletons()
    {
        var cells = new[] { 1, 2, 3 };
        Neighbors<int> none = _ => [];
        var comps = Components.Find(cells, none);
        Assert.Equal(3, comps.Count);
        Assert.All(comps, c => Assert.Single(c));
    }
}
