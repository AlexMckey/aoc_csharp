using McKeyLib.Traverse;

namespace McKeyLib.Tests.Traverse;

public class TopoSortTests
{
    [Fact]
    public void Kahn_linear_dag()
    {
        Neighbors<string> succ = u => u switch
        {
            "A" => ["B"],
            "B" => ["C"],
            _ => [],
        };
        var order = TopoSort.Kahn(["A", "B", "C"], succ);
        Assert.NotNull(order);
        Assert.Equal(["A", "B", "C"], order);
    }

    [Fact]
    public void Kahn_cycle_returns_null()
    {
        Neighbors<string> succ = u => u switch
        {
            "A" => ["B"],
            "B" => ["A"],
            _ => [],
        };
        Assert.Null(TopoSort.Kahn(["A", "B"], succ));
    }

    [Fact]
    public void FromEdges()
    {
        var order = TopoSort.FromEdges([("A", "B"), ("B", "C"), ("A", "C")])!.ToList();
        Assert.Equal(3, order.Count);
        Assert.True(order.IndexOf("A") < order.IndexOf("B"));
        Assert.True(order.IndexOf("B") < order.IndexOf("C"));
        Assert.True(order.IndexOf("A") < order.IndexOf("C"));
    }

    [Fact]
    public void FromEdges_cycle()
    {
        Assert.Null(TopoSort.FromEdges([("A", "B"), ("B", "A")]));
    }
}
