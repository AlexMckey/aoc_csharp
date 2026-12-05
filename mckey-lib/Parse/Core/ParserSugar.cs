namespace McKeyLib.Parse;

/// <summary>
/// Day-code sugar: materialize list parsers.
/// </summary>
/// <remarks>
/// To build a record from a tuple parser, use
/// <c>parser.Map(t =&gt; t.Create&lt;T&gt;())</c> (<see cref="McKeyLib.Collections.TupleCreateExtensions"/>).
/// A single-arg <c>As&lt;T&gt;()</c> is not possible on a delegate <c>Parser&lt;(TA,TB)&gt;</c>
/// because C# requires all type arguments when any are specified explicitly.
/// </remarks>
public static class ParserSugar
{
    public static Parser<List<T>> ToList<T>(this Parser<IReadOnlyList<T>> p) =>
        p.Map(xs => xs as List<T> ?? xs.ToList());

    public static Parser<T[]> ToArray<T>(this Parser<IReadOnlyList<T>> p) =>
        p.Map(xs => xs as T[] ?? xs.ToArray());

    public static Parser<HashSet<T>> ToHashSet<T>(this Parser<IReadOnlyList<T>> p) =>
        p.Map(xs => xs as HashSet<T> ?? xs.ToHashSet());
}
