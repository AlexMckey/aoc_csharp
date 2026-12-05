using McKeyLib.Parse;

namespace McKeyLib.Parser;

/// <summary>Run type-first parsers: <c>p.Parse(text)</c>.</summary>
public static class ParserRun
{
    /// <summary>Parse <paramref name="text"/>; throw <see cref="ParseException"/> on failure.</summary>
    public static T Parse<T>(this Parser<T> parser, string text)
    {
        ArgumentNullException.ThrowIfNull(parser);
        ArgumentNullException.ThrowIfNull(text);
        return parser(text).GetOrThrow();
    }

    /// <summary>Parse without throwing.</summary>
    public static Parsed<T> TryParse<T>(this Parser<T> parser, string text)
    {
        ArgumentNullException.ThrowIfNull(parser);
        ArgumentNullException.ThrowIfNull(text);
        return parser(text);
    }
}

/// <summary>
/// Materializers / Map for type-first files that only import <c>McKeyLib.Parser</c>
/// (same semantics as <see cref="ParserSugar"/> in Parse).
/// </summary>
public static class ParserMaterialize
{
    public static Parser<List<T>> ToList<T>(this Parser<IReadOnlyList<T>> p) =>
        ParserOps.Map(p, xs => xs as List<T> ?? xs.ToList());

    public static Parser<T[]> ToArray<T>(this Parser<IReadOnlyList<T>> p) =>
        ParserOps.Map(p, xs => xs as T[] ?? xs.ToArray());

    public static Parser<HashSet<T>> ToHashSet<T>(this Parser<IReadOnlyList<T>> p) =>
        ParserOps.Map(p, xs => xs as HashSet<T> ?? xs.ToHashSet());

    /// <summary>Map result. Prefer only <c>using McKeyLib.Parser</c> (clashes with Parse.ParserOps.Map if both imported).</summary>
    public static Parser<TOut> Map<T, TOut>(this Parser<T> p, Func<T, TOut> f) =>
        ParserOps.Map(p, f);
}
