namespace McKeyLib.Memoization;

/// <summary>
/// Recursive memo body: call <paramref name="recur"/> so subproblems hit the cache.
/// Analog of Kotlin <c>(recur, key) -&gt; V</c> / Rust <c>Fn(&amp;dyn Fn(K)-&gt;V, K)-&gt;V</c>.
/// </summary>
public delegate TValue MemoRecur<TKey, TValue>(Func<TKey, TValue> recur, TKey key)
    where TKey : notnull;

/// <summary>
/// Single-threaded function memoization for pure / recursive DP (typical AoC).
/// </summary>
/// <remarks>
/// <para>
/// Namespace is <c>McKeyLib.Memoization</c> (not <c>…Memo</c>) so the type name
/// <see cref="Memo"/> does not collide with the namespace in C#.
/// </para>
/// Multi-arg keys: pack into a <c>ValueTuple</c> or record.
/// No cycle detection — cyclic dependencies stack-overflow (same as Kotlin/Rust).
/// </remarks>
public static class Memo
{
    /// <summary>Memoize a non-recursive pure function.</summary>
    public static Func<TKey, TValue> Of<TKey, TValue>(Func<TKey, TValue> f)
        where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(f);
        var cache = new Dictionary<TKey, TValue>();
        return key =>
        {
            if (cache.TryGetValue(key, out var hit))
                return hit;
            var value = f(key);
            cache[key] = value;
            return value;
        };
    }

    /// <summary>
    /// Memoize a recursive function.
    /// <c>body(recur, key)</c> — call <c>recur(k)</c> for subproblems so they hit the cache.
    /// </summary>
    /// <example>
    /// <code>
    /// var fib = Memo.Rec&lt;int, long&gt;((fib, n) =&gt;
    ///     n &lt;= 1 ? n : fib(n - 1) + fib(n - 2));
    /// </code>
    /// </example>
    public static Func<TKey, TValue> Rec<TKey, TValue>(MemoRecur<TKey, TValue> body)
        where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(body);
        var cache = new Dictionary<TKey, TValue>();
        Func<TKey, TValue>? memoized = null;
        memoized = key =>
        {
            if (cache.TryGetValue(key, out var hit))
                return hit;
            var value = body(memoized!, key);
            cache[key] = value;
            return value;
        };
        return memoized;
    }
}
