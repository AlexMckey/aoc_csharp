namespace McKeyLib.AocParse;

/// <summary>
/// Cursor parser for type <typeparamref name="T"/>. Not a fragment delegate:
/// <see cref="ParseFrom"/> consumes only what this type needs.
/// </summary>
public interface IParse<T>
{
    Parsed<T> ParseFrom(Cursor cursor);

    /// <summary>Parse a complete fragment. Trailing newlines are allowed; other leftover is an error.</summary>
    Parsed<T> Parse(string input)
    {
        var c = new Cursor(input);
        return ParseFrom(c).FlatMap(v => c.ExpectEnd().Map(_ => v));
    }

    /// <summary>
    /// Parse a complete fragment of newline-normalized input.
    /// Nothing may remain in the cursor window after the parser runs.
    /// </summary>
    Parsed<T> ParseExact(string input)
    {
        var c = new Cursor(input);
        return ParseFrom(c).FlatMap(v => c.ExpectEndExact().Map(_ => v));
    }
}

internal sealed class FuncParse<T>(Func<Cursor, Parsed<T>> parse) : IParse<T>
{
    public Parsed<T> ParseFrom(Cursor cursor) => parse(cursor);
}

public static class AoCParserExtensions
{
    public static T Run<T>(this IParse<T> parser, string input) =>
        parser.Parse(input).GetOrThrow();

    public static T RunExact<T>(this IParse<T> parser, string input) =>
        parser.ParseExact(input).GetOrThrow();

    public static Parsed<T> TryParse<T>(this IParse<T> parser, string input) =>
        parser.Parse(input);

    public static IParse<TOut> Map<T, TOut>(this IParse<T> parser, Func<T, TOut> f)
    {
        ArgumentNullException.ThrowIfNull(parser);
        return new FuncParse<TOut>(c => parser.ParseFrom(c).Map(f));
    }

    public static IParse<TOut> MapParse<T, TOut>(this IParse<T> parser, Func<T, TOut> f) =>
        parser.Map(f);

    public static IParse<TOut> Into<T, TOut>(this IParse<T> parser, Func<T, TOut> f) =>
        parser.Map(f);

    public static IParse<TOut> EMap<T, TOut>(this IParse<T> parser, Func<T, Parsed<TOut>> f)
    {
        ArgumentNullException.ThrowIfNull(parser);
        return Combinators.EMap(parser, f);
    }

    public static IParse<TOut> Validate<T, TOut>(this IParse<T> parser, Func<T, Result<TOut>> f)
    {
        ArgumentNullException.ThrowIfNull(parser);
        return Combinators.Validate(parser, f);
    }

    public static IParse<TOut> FlatMap<T, TOut>(this IParse<T> parser, Func<T, IParse<TOut>> f)
    {
        ArgumentNullException.ThrowIfNull(parser);
        return Combinators.FlatMap(parser, f);
    }

    public static IParse<(T, TOther)> Zip<T, TOther>(this IParse<T> parser, IParse<TOther> other) =>
        Combinators.Zip(parser, other);

    public static IParse<TOther> ThenKeep<T, TOther>(this IParse<T> parser, IParse<TOther> other) =>
        Combinators.ThenKeep(parser, other);

    public static IParse<T> KeepThen<T, TOther>(this IParse<T> parser, IParse<TOther> other) =>
        Combinators.KeepThen(parser, other);

    public static IParse<T> Between<T, TOpen, TClose>(
        this IParse<T> parser,
        IParse<TOpen> open,
        IParse<TClose> close) =>
        Combinators.Between(parser, open, close);

    /// <summary>Parse <paramref name="parser"/> on an already-normalized origin window.</summary>
    public static Parsed<T> ParseWindow<T>(this IParse<T> parser, string origin, int lo, int hi)
    {
        var sub = Cursor.FromWindow(origin, lo, hi);
        return parser.ParseFrom(sub).FlatMap(v => sub.ExpectEndExact().Map(_ => v));
    }

    public static IParse<List<T>> SepBy<T>(this IParse<T> parser, string spec) =>
        Combinators.SepBy(parser, spec);

    public static IParse<List<T>> SepBy<T>(this IParse<T> parser, string spec, bool dropEmpty) =>
        Combinators.SepBy(parser, spec, dropEmpty);

    public static IParse<List<T>> SepBy<T>(this IParse<T> parser, Sep sep) =>
        Combinators.SepBy(parser, sep);

    public static IParse<List<T>> SepBy1<T>(this IParse<T> parser, string spec) =>
        Combinators.SepBy1(parser, spec);

    public static IParse<List<T>> SepBy1<T>(this IParse<T> parser, string spec, bool dropEmpty) =>
        Combinators.SepBy1(parser, spec, dropEmpty);

    public static IParse<List<T>> SepBy1<T>(this IParse<T> parser, Sep sep) =>
        Combinators.SepBy1(parser, sep);

    public static IParse<List<T>> Many<T>(this IParse<T> parser) => Combinators.Many(parser);

    public static IParse<List<T>> Many1<T>(this IParse<T> parser) => Combinators.Many1(parser);

    public static IParse<T?> Opt<T>(this IParse<T> parser) => Combinators.Opt(parser);

    public static IParse<List<T>> Lines<T>(this IParse<T> parser) => Combinators.Lines(parser);

    public static IParse<List<T>> Lines1<T>(this IParse<T> parser) => Combinators.Lines1(parser);

    public static IParse<List<T>> Blocks<T>(this IParse<T> parser) => Combinators.Blocks(parser);

    public static IParse<List<T>> Blocks1<T>(this IParse<T> parser) => Combinators.Blocks1(parser);

    public static IParse<List<T>> Glued<T>(this IParse<T> parser) => Combinators.Glued(parser);

    public static IParse<List<T>> Words<T>(this IParse<T> parser) => Combinators.Words(parser);

    public static IParse<List<T>> Csv<T>(this IParse<T> parser) => Combinators.Csv(parser);

    public static IParse<T> Attempt<T>(this IParse<T> parser) => Combinators.Attempt(parser);

    public static IParse<T> Cut<T>(this IParse<T> parser) => Combinators.Cut(parser);

    public static IParse<(T, T)> Pair<T>(this IParse<T> parser, string sep = "\n") =>
        Combinators.Pair(parser, sep);

    public static IParse<T> Field<T>(this IParse<T> parser, string name) =>
        Combinators.Field(name, parser);

    /// <summary>Type-driven parse (Layer 1 / registered / <c>[Fmt]</c>).</summary>
    public static T Parse<T>(this string input) => global::McKeyLib.AocParse.AoCParser.Of<T>().Run(input);

    /// <summary>Type-driven parse returning <see cref="Parsed{T}"/>.</summary>
    public static Parsed<T> ParseOrError<T>(this string input) =>
        global::McKeyLib.AocParse.AoCParser.Of<T>().Parse(input);
}
