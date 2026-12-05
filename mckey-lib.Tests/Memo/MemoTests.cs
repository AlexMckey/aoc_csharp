using McKeyLib.Memoization;

namespace McKeyLib.Tests.Memoization;

public class MemoTests
{
    [Fact]
    public void Rec_fibonacci()
    {
        var fib = Memo.Rec<int, long>((fib, n) =>
            n <= 1 ? n : fib(n - 1) + fib(n - 2));

        Assert.Equal(0, fib(0));
        Assert.Equal(1, fib(1));
        Assert.Equal(55, fib(10));
        Assert.Equal(102_334_155L, fib(40));
    }

    [Fact]
    public void Rec_factorial()
    {
        var fact = Memo.Rec<int, long>((f, n) => n <= 1 ? 1 : n * f(n - 1));
        Assert.Equal(3_628_800L, fact(10));
    }

    [Fact]
    public void Rec_hits_cache_on_second_call()
    {
        var calls = 0;
        var fib = Memo.Rec<int, long>((fib, n) =>
        {
            calls++;
            return n <= 1 ? n : fib(n - 1) + fib(n - 2);
        });

        _ = fib(10);
        var afterFirst = calls;
        Assert.True(afterFirst <= 11, $"calls={afterFirst}");

        _ = fib(10);
        Assert.Equal(afterFirst, calls);
    }

    [Fact]
    public void Rec_fib_bounded_calls()
    {
        var calls = 0;
        var fib = Memo.Rec<int, long>((fib, n) =>
        {
            calls++;
            return n <= 1 ? n : fib(n - 1) + fib(n - 2);
        });

        _ = fib(40);
        // Without memo: exponential; with memo: one entry per n in 0..40
        Assert.True(calls <= 41, $"calls={calls}");
    }

    [Fact]
    public void Of_caches()
    {
        var calls = 0;
        var doubleIt = Memo.Of<int, int>(n =>
        {
            calls++;
            return n * 2;
        });

        Assert.Equal(42, doubleIt(21));
        Assert.Equal(42, doubleIt(21));
        Assert.Equal(1, calls);
        Assert.Equal(6, doubleIt(3));
        Assert.Equal(2, calls);
    }

    [Fact]
    public void Of_independent_caches()
    {
        var c1 = 0;
        var c2 = 0;
        var f1 = Memo.Of<int, int>(x => { c1++; return x; });
        var f2 = Memo.Of<int, int>(x => { c2++; return x; });

        _ = f1(1);
        _ = f1(1);
        _ = f2(1);
        Assert.Equal(1, c1);
        Assert.Equal(1, c2);
    }

    [Fact]
    public void Rec_tuple_key()
    {
        var add = Memo.Rec<(int A, int B), int>((_, s) => s.A + s.B);
        Assert.Equal(5, add((2, 3)));
        Assert.Equal(5, add((2, 3)));
    }

    [Fact]
    public void Rec_record_key()
    {
        var add = Memo.Rec<Key, int>((_, k) => k.A + k.B);
        Assert.Equal(5, add(new Key(2, 3)));
    }

    private sealed record Key(int A, int B);
}
