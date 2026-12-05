namespace McKeyLib.Collections;

/// <summary>
/// Split a sequence of pairs into two sequences (Kotlin/Scala <c>unzip</c>).
/// </summary>
public static class UnzipExtensions
{
    /// <summary>
    /// One pass: <c>[(a1,b1), (a2,b2), ...]</c> → <c>([a1,a2,...], [b1,b2,...])</c>.
    /// </summary>
    public static (List<T1> First, List<T2> Second) Unzip<T1, T2>(
        this IEnumerable<(T1 First, T2 Second)> source)
    {
        ArgumentNullException.ThrowIfNull(source);

        var first = new List<T1>();
        var second = new List<T2>();

        if (source is ICollection<(T1, T2)> coll)
        {
            first.Capacity = coll.Count;
            second.Capacity = coll.Count;
        }

        foreach (var (a, b) in source)
        {
            first.Add(a);
            second.Add(b);
        }

        return (first, second);
    }

    /// <summary>Unzip <see cref="KeyValuePair{TKey,TValue}"/> sequence into keys and values.</summary>
    public static (List<TKey> Keys, List<TValue> Values) Unzip<TKey, TValue>(
        this IEnumerable<KeyValuePair<TKey, TValue>> source)
    {
        ArgumentNullException.ThrowIfNull(source);

        var keys = new List<TKey>();
        var values = new List<TValue>();

        if (source is ICollection<KeyValuePair<TKey, TValue>> coll)
        {
            keys.Capacity = coll.Count;
            values.Capacity = coll.Count;
        }

        foreach (var kv in source)
        {
            keys.Add(kv.Key);
            values.Add(kv.Value);
        }

        return (keys, values);
    }
}
