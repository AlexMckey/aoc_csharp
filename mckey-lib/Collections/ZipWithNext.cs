namespace McKeyLib.Collections;

/// <summary>
/// Adjacent pairs of a sequence (Kotlin <c>zipWithNext</c>).
/// <c>[a,b,c,d]</c> → <c>[(a,b),(b,c),(c,d)]</c>.
/// </summary>
public static class ZipWithNextExtensions
{
    /// <summary>
    /// Consecutive pairs. Empty or single-element sequences yield nothing.
    /// Single-pass (does not re-enumerate <paramref name="source"/>).
    /// </summary>
    public static IEnumerable<(T Current, T Next)> ZipWithNext<T>(this IEnumerable<T> source)
    {
        ArgumentNullException.ThrowIfNull(source);

        using var e = source.GetEnumerator();
        if (!e.MoveNext())
            yield break;

        var prev = e.Current;
        while (e.MoveNext())
        {
            yield return (prev, e.Current);
            prev = e.Current;
        }
    }

    /// <summary>
    /// Map each consecutive pair with <paramref name="map"/>.
    /// Equivalent to Kotlin <c>zipWithNext { a, b -&gt; ... }</c>.
    /// </summary>
    public static IEnumerable<TResult> ZipWithNext<T, TResult>(
        this IEnumerable<T> source,
        Func<T, T, TResult> map)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(map);

        using var e = source.GetEnumerator();
        if (!e.MoveNext())
            yield break;

        var prev = e.Current;
        while (e.MoveNext())
        {
            yield return map(prev, e.Current);
            prev = e.Current;
        }
    }
}
