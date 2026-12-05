namespace McKeyLib.Collections;

/// <summary>
/// Split a sequence into two lists by a predicate (Kotlin <c>partition</c>).
/// </summary>
public static class PartitionExtensions
{
    /// <summary>
    /// One pass: items where <paramref name="predicate"/> is true →
    /// <c>Match</c>, the rest → <c>Rest</c>.
    /// </summary>
    /// <returns>
    /// <c>(Matched, Unmatched)</c> — both are new <see cref="List{T}"/> instances
    /// (possibly empty). Order within each list matches <paramref name="source"/>.
    /// </returns>
    /// <remarks>
    /// Element name <c>Rest</c> is reserved for tuple names in C# — use <c>Unmatched</c>.
    /// </remarks>
    public static (List<T> Matched, List<T> Unmatched) Partition<T>(
        this IEnumerable<T> source,
        Func<T, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(predicate);

        var matched = new List<T>();
        var unmatched = new List<T>();
        foreach (var item in source)
        {
            if (predicate(item))
                matched.Add(item);
            else
                unmatched.Add(item);
        }

        return (matched, unmatched);
    }
}
