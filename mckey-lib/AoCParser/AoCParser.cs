using System.Numerics;
using System.Text.RegularExpressions;
using McKeyLib.Geometry;
using McKeyLib.Grid;

namespace McKeyLib.AocParse;

/// <summary>
/// Declarative AoC input parsing (AocParse — C#, aligned with Scala).
/// Four layers, each sugar over the next: type-driven <see cref="Of{T}"/>,
/// <c>[Fmt]</c> templates, combinators, then domain givens next to the type.
/// </summary>
public static class AoCParser
{
    public static IParse<T> From<T>(Func<Cursor, Parsed<T>> parse) =>
        new FuncParse<T>(parse);

    public static IParse<T> Whole<T>(Func<string, Parsed<T>> parse) =>
        From(c => parse(c.TakeRest()));

    public static IParse<T> Total<T>(Func<string, T> parse) =>
        Whole(s => Parsed<T>.Success(parse(s)));

    public static IParse<T> Pure<T>(T value) =>
        From(_ => Parsed<T>.Success(value));

    public static IParse<T> Of<T>() => Layer0.Of<T>();

    public static IParse<T> Fmt<T>(string template)
    {
        var p = FmtDerive.Build<T>(template);
        Layer0.Register(p);
        return p;
    }

    public static void Register<T>(IParse<T> parser) => Layer0.Register(parser);

    public static string Explain<T>(string sample) => Layer0.Explain(typeof(T), sample);

    public static string ExplainSeparator(string input) => Sep.Explain(input);

    public static string ChooseSeparator(string input) =>
        Sep.Choose(Sep.StripTrailingLFs(Cursor.NormalizeNewlines(input))).Key;

    public static IParse<int> Int => Primitives.Int;
    public static IParse<long> Long => Primitives.Long;
    public static IParse<double> Double => Primitives.Double;
    public static IParse<BigInteger> BigInt => Primitives.BigInt;
    public static IParse<char> Char => Primitives.Char;
    public static IParse<bool> Boolean => Primitives.Boolean;
    public static IParse<Word> Word => Primitives.Word;
    public static IParse<Line> Line => Primitives.Line;
    public static IParse<Rest> Rest => Primitives.Rest;
    public static IParse<Digits> Digits => Primitives.Digits;
    public static IParse<Bits> Bits => Primitives.Bits;
    public static IParse<Dir> Dir => Primitives.Dir;
    public static IParse<Pos> Pos => Primitives.Pos;
    public static IParse<Grid<char>> Board => Primitives.Board;

    public static IParse<Unit> Lit(string s) => Combinators.Lit(s);
    public static IParse<Unit> SoftWs => Combinators.SoftWs;
    public static IParse<List<T>> Glued<T>(IParse<T> parser) => Combinators.Glued(parser);
    public static IParse<Unit> End => Combinators.End;
    public static IParse<Unit> DiscardWord => Combinators.DiscardWord;
    public static IParse<Unit> DiscardUntil(string stop) => Combinators.DiscardUntil(stop);
    public static IParse<Unit> DiscardUntilReady<T>(IParse<T> parser) => Combinators.DiscardUntilReady(parser);

    public static IParse<T> Field<T>(string name, IParse<T> parser) => Combinators.Field(name, parser);
    public static IParse<T> ValueUntil<T>(string stop, IParse<T> parser) => Combinators.ValueUntil(stop, parser);
    public static IParse<List<T>> SepUntil<T>(string sep, string stop, IParse<T> parser) =>
        Combinators.SepUntil(sep, stop, parser);

    public static IParse<T> Either<T>(IParse<T> left, IParse<T> right) => Combinators.Either(left, right);

    public static IParse<T> Or<T>(IParse<T> left, IParse<T> right) => Combinators.Either(left, right);

    public static IParse<(TA, TB)> Zip<TA, TB>(IParse<TA> left, IParse<TB> right) =>
        Combinators.Zip(left, right);

    public static IParse<string> Regex(string pattern, string expected) =>
        Combinators.Regex(pattern, expected);

    public static IParse<List<T>> Extract<T>(Regex regex, IParse<T> parser) =>
        Combinators.Extract(regex, parser);

    public static IParse<List<int>> Ints => Combinators.Ints;
    public static IParse<List<long>> Longs => Combinators.Longs;

    public static IParse<Grid<int>> DigitGrid(int width, int height) =>
        Combinators.DigitGrid(width, height);

    public static IParse<(List<TBody> Body, TLast Last)> LeadingBlocks<TBody, TLast>(
        IParse<TBody> body,
        IParse<TLast> last) =>
        Combinators.LeadingBlocks(body, last);

    public static T Unsafe<T>(IParse<T> parser, string input) => parser.Run(input);
}
