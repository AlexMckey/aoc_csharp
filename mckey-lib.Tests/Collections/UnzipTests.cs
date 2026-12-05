using McKeyLib.Collections;

namespace McKeyLib.Tests.Collections;

public class UnzipTests
{
    [Fact]
    public void Unzip_pairs()
    {
        var (left, right) = new[] { (1, "a"), (2, "b"), (3, "c") }.Unzip();
        Assert.Equal(new[] { 1, 2, 3 }, left);
        Assert.Equal(new[] { "a", "b", "c" }, right);
    }

    [Fact]
    public void Unzip_empty()
    {
        var (a, b) = Array.Empty<(int, string)>().Unzip();
        Assert.Empty(a);
        Assert.Empty(b);
    }

    [Fact]
    public void Unzip_key_value_pairs()
    {
        var map = new Dictionary<string, int> { ["x"] = 1, ["y"] = 2 };
        var (keys, values) = map.Unzip();
        Assert.Equal(2, keys.Count);
        Assert.Equal(2, values.Count);
        Assert.Equal(keys.Zip(values).ToDictionary(t => t.First, t => t.Second), map);
    }
}
