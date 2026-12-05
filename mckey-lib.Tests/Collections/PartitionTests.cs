using McKeyLib.Collections;

namespace McKeyLib.Tests.Collections;

public class PartitionTests
{
    [Fact]
    public void Partition_splits_by_predicate()
    {
        var (evens, odds) = new[] { 1, 2, 3, 4, 5 }.Partition(x => x % 2 == 0);
        Assert.Equal([2, 4], evens);
        Assert.Equal([1, 3, 5], odds);
    }

    [Fact]
    public void Partition_preserves_order()
    {
        var (matched, unmatched) = new[] { "aa", "b", "ccc", "dd", "e" }.Partition(s => s.Length >= 2);
        Assert.Equal(["aa", "ccc", "dd"], matched);
        Assert.Equal(["b", "e"], unmatched);
    }

    [Fact]
    public void Partition_empty_source()
    {
        var (matched, unmatched) = Array.Empty<int>().Partition(_ => true);
        Assert.Empty(matched);
        Assert.Empty(unmatched);
    }

    [Fact]
    public void Partition_all_match()
    {
        var (matched, unmatched) = new[] { 1, 2, 3 }.Partition(_ => true);
        Assert.Equal([1, 2, 3], matched);
        Assert.Empty(unmatched);
    }

    [Fact]
    public void Partition_none_match()
    {
        var (matched, unmatched) = new[] { 1, 2, 3 }.Partition(_ => false);
        Assert.Empty(matched);
        Assert.Equal([1, 2, 3], unmatched);
    }

    [Fact]
    public void Partition_null_args_throw()
    {
        IEnumerable<int>? source = null;
        Assert.Throws<ArgumentNullException>(() => source!.Partition(x => x > 0));
        Assert.Throws<ArgumentNullException>(() => new[] { 1 }.Partition(null!));
    }

    [Fact]
    public void Partition_single_pass()
    {
        var calls = 0;
        IEnumerable<int> Once()
        {
            calls++;
            yield return 1;
            yield return 2;
            yield return 3;
        }

        var (matched, unmatched) = Once().Partition(x => x != 2);
        Assert.Equal(1, calls);
        Assert.Equal([1, 3], matched);
        Assert.Equal([2], unmatched);
    }
}
