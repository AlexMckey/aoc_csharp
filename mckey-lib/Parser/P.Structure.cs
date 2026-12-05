using McKeyLib.Parse;

namespace McKeyLib.Parser;

public static partial class P
{
    public static Parser<IReadOnlyList<T>> Lines<T>(Parser<T> p) => Parse.P.Lines(p);

    public static Parser<IReadOnlyList<T>> NonEmptyLines<T>(Parser<T> p) => Parse.P.NonEmptyLines(p);

    /// <summary>Homogeneous blank-line blocks.</summary>
    public static Parser<IReadOnlyList<T>> Blocks<T>(Parser<T> p) => Parse.P.Blocks(p);

    /// <summary>Exactly two heterogeneous blank-line blocks.</summary>
    public static Parser<(T1, T2)> Blocks<T1, T2>(Parser<T1> p1, Parser<T2> p2) =>
        Parse.P.Blocks(p1, p2);

    /// <summary>Exactly three heterogeneous blank-line blocks.</summary>
    public static Parser<(T1, T2, T3)> Blocks<T1, T2, T3>(Parser<T1> p1, Parser<T2> p2, Parser<T3> p3) =>
        Parse.P.Blocks(p1, p2, p3);

    public static Parser<(IReadOnlyList<TBody> Body, TLast Last)> LeadingBlocks<TBody, TLast>(
        Parser<TBody> body,
        Parser<TLast> last) =>
        Parse.P.LeadingBlocks(body, last);
}
