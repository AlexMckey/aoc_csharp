using McKeyLib.Parse;

namespace McKeyLib.Parser;

public static partial class P
{
    /// <summary>
    /// Split by <paramref name="delim"/> (regex) and parse each token as <typeparamref name="T"/>.
    /// Returns <see cref="IReadOnlyList{T}"/> — materialize with <see cref="List{T}"/> /
    /// <see cref="Set{T}"/> / <see cref="Array{T}"/> when the day <c>Data</c> needs a concrete type.
    /// </summary>
    public static Parser<IReadOnlyList<T>> Seq<T>(string delim, bool keepEmpty = false)
        where T : notnull =>
        Parse.P.SplitSeq(delim, Of<T>(), keepEmpty);

    /// <summary><see cref="Seq{T}"/> then materialize to <see cref="List{T}"/>.</summary>
    public static Parser<List<T>> List<T>(string delim, bool keepEmpty = false)
        where T : notnull =>
        ParserMaterialize.ToList(Seq<T>(delim, keepEmpty));

    /// <summary><see cref="Seq{T}"/> then materialize to <see cref="HashSet{T}"/>.</summary>
    public static Parser<HashSet<T>> Set<T>(string delim, bool keepEmpty = false)
        where T : notnull =>
        ParserMaterialize.ToHashSet(Seq<T>(delim, keepEmpty));

    /// <summary><see cref="Seq{T}"/> then materialize to <c>T[]</c>.</summary>
    public static Parser<T[]> Array<T>(string delim, bool keepEmpty = false)
        where T : notnull =>
        ParserMaterialize.ToArray(Seq<T>(delim, keepEmpty));
}
