using McKeyLib.Parse;

namespace McKeyLib.Parser;

public static partial class P
{
    // --- heterogeneous tuples (type args = field types) ---

    public static Parser<(T1, T2)> Tup<T1, T2>(string delim, IReadOnlyList<string>? labels = null)
        where T1 : notnull
        where T2 : notnull =>
        Parse.P.Splits(delim, Of<T1>(), Of<T2>(), labels);

    public static Parser<(T1, T2, T3)> Tup<T1, T2, T3>(string delim, IReadOnlyList<string>? labels = null)
        where T1 : notnull
        where T2 : notnull
        where T3 : notnull =>
        Parse.P.Splits(delim, Of<T1>(), Of<T2>(), Of<T3>(), labels);

    public static Parser<(T1, T2, T3, T4)> Tup<T1, T2, T3, T4>(
        string delim,
        IReadOnlyList<string>? labels = null)
        where T1 : notnull
        where T2 : notnull
        where T3 : notnull
        where T4 : notnull =>
        Parse.P.Splits(delim, Of<T1>(), Of<T2>(), Of<T3>(), Of<T4>(), labels);

    public static Parser<(T1, T2, T3, T4, T5)> Tup<T1, T2, T3, T4, T5>(
        string delim,
        IReadOnlyList<string>? labels = null)
        where T1 : notnull
        where T2 : notnull
        where T3 : notnull
        where T4 : notnull
        where T5 : notnull =>
        Parse.P.Splits(delim, Of<T1>(), Of<T2>(), Of<T3>(), Of<T4>(), Of<T5>(), labels);

    public static Parser<(T1, T2, T3, T4, T5, T6)> Tup<T1, T2, T3, T4, T5, T6>(
        string delim,
        IReadOnlyList<string>? labels = null)
        where T1 : notnull
        where T2 : notnull
        where T3 : notnull
        where T4 : notnull
        where T5 : notnull
        where T6 : notnull =>
        Parse.P.Splits(delim, Of<T1>(), Of<T2>(), Of<T3>(), Of<T4>(), Of<T5>(), Of<T6>(), labels);

    // --- same-type short forms ---

    /// <summary>Two fields of the same type, e.g. <c>P.Pair&lt;int&gt;("|")</c>.</summary>
    public static Parser<(T, T)> Pair<T>(string delim = @"\s+", IReadOnlyList<string>? labels = null)
        where T : notnull =>
        Tup<T, T>(delim, labels);

    /// <summary>Three fields of the same type.</summary>
    public static Parser<(T, T, T)> Triple<T>(string delim = @"\s+", IReadOnlyList<string>? labels = null)
        where T : notnull =>
        Tup<T, T, T>(delim, labels);

    // --- regex capture groups → typed tuple ---

    /// <summary>
    /// Full-match regex; capture groups (1..) parsed as type args.
    /// Prefer over writing <c>P.Int, P.Int</c> by hand.
    /// </summary>
    public static Parser<(T1, T2)> Match<T1, T2>(string pattern, IReadOnlyList<string>? labels = null)
        where T1 : notnull
        where T2 : notnull =>
        Parse.P.Matches(pattern, Of<T1>(), Of<T2>(), labels);

    public static Parser<(T1, T2, T3)> Match<T1, T2, T3>(
        string pattern,
        IReadOnlyList<string>? labels = null)
        where T1 : notnull
        where T2 : notnull
        where T3 : notnull =>
        Parse.P.Matches(pattern, Of<T1>(), Of<T2>(), Of<T3>(), labels);

    public static Parser<(T1, T2, T3, T4)> Match<T1, T2, T3, T4>(
        string pattern,
        IReadOnlyList<string>? labels = null)
        where T1 : notnull
        where T2 : notnull
        where T3 : notnull
        where T4 : notnull =>
        Parse.P.Matches(pattern, Of<T1>(), Of<T2>(), Of<T3>(), Of<T4>(), labels);

    // --- reflection (scalars → primary ctor) ---

    /// <summary>Split by regex delim and build <typeparamref name="T"/> via primary constructor (layer C).</summary>
    public static Parser<T> Rec<T>(string delim) => Parse.P.SplitTo<T>(delim);

    /// <summary>Full-match regex groups → primary constructor of <typeparamref name="T"/>.</summary>
    public static Parser<T> RecMatch<T>(string pattern) => Parse.P.MatchTo<T>(pattern);
}
