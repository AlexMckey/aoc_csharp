using McKeyLib.Collections;

namespace McKeyLib.Tests.Collections;

public class ZipWithNextTests
{
    [Fact]
    public void ZipWithNext_pairs()
    {
        var pairs = new[] { 1, 2, 3, 4 }.ZipWithNext().ToList();
        Assert.Equal(new[] { (1, 2), (2, 3), (3, 4) }, pairs);
    }

    [Fact]
    public void ZipWithNext_empty_and_single()
    {
        Assert.Empty(Array.Empty<int>().ZipWithNext());
        Assert.Empty(new[] { 42 }.ZipWithNext());
    }

    [Fact]
    public void ZipWithNext_map_diffs()
    {
        var diffs = new[] { 1, 3, 6, 10 }.ZipWithNext((a, b) => b - a).ToList();
        Assert.Equal(new[] { 2, 3, 4 }, diffs);
    }

    [Fact]
    public void ZipWithNext_map_all()
    {
        Assert.True(new[] { 1, 2, 3, 4 }.ZipWithNext((a, b) => b > a).All(x => x));
        Assert.False(new[] { 1, 3, 2 }.ZipWithNext((a, b) => b > a).All(x => x));
    }

    [Fact]
    public void ZipWithNext_single_pass()
    {
        var calls = 0;
        IEnumerable<int> Once()
        {
            calls++;
            yield return 1;
            yield return 2;
            yield return 3;
        }

        var pairs = Once().ZipWithNext().ToList();
        Assert.Equal(1, calls); // not Zip + Skip(1) double enumeration
        Assert.Equal(new[] { (1, 2), (2, 3) }, pairs);
    }

    [Fact]
    public void ZipWithNext_null_throws()
    {
        IEnumerable<int>? src = null;
        Assert.Throws<ArgumentNullException>(() => src!.ZipWithNext().ToList());
        Func<int, int, int>? map = null;
        Assert.Throws<ArgumentNullException>(() => new[] { 1 }.ZipWithNext(map!).ToList());
    }
}
