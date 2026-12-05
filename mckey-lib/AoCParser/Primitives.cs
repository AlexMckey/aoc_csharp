using System.Globalization;
using System.Numerics;
using McKeyLib.Geometry;
using McKeyLib.Grid;

namespace McKeyLib.AocParse;

internal static class Primitives
{
    public static readonly IParse<int> Int = Integral("Int", s =>
        int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : (int?)null);

    public static readonly IParse<long> Long = Integral("Long", s =>
        long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : (long?)null);

    public static readonly IParse<BigInteger> BigInt = new FuncParse<BigInteger>(
        c => ParseSignedIntegral(c, "BigInt", s =>
            BigInteger.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v)
                ? v
                : (BigInteger?)null));

    public static readonly IParse<double> Double = new FuncParse<double>(ParseDoubleToken);

    public static readonly IParse<char> Char = new FuncParse<char>(
        c =>
        {
            if (c.IsEmpty)
                return Parsed<char>.Fail(c.Error("expected char"));
            var ch = c.CharAt(0);
            c.Advance(1);
            return Parsed<char>.Success(ch);
        });

    public static readonly IParse<bool> Boolean = new FuncParse<bool>(
        c =>
        {
            var mark = c.AbsolutePos;
            switch (c.TakeWordHere())
            {
                case Parsed<string>.Err e:
                    return Parsed<bool>.Fail(e.Error);
                case Parsed<string>.Ok ok:
                    return ok.Value.ToLowerInvariant() switch
                    {
                        "true" => Parsed<bool>.Success(true),
                        "false" => Parsed<bool>.Success(false),
                        var token => Parsed<bool>.Fail(
                            c.ErrorAt(mark, $"expected bool, got {Cursor.Preview(token)}").AsCommitted()),
                    };
                default:
                    throw new InvalidOperationException();
            }
        });

    public static readonly IParse<Word> Word = new FuncParse<Word>(
        c => c.TakeWordHere().Map(s => new Word(s)));

    public static readonly IParse<Line> Line = new FuncParse<Line>(
        c => c.TakeLine().Map(s => new Line(s)));

    public static readonly IParse<Rest> Rest = new FuncParse<Rest>(
        c => Parsed<Rest>.Success(new Rest(c.TakeRest())));

    public static readonly IParse<Digits> Digits = new FuncParse<Digits>(
        c =>
        {
            var mark = c.AbsolutePos;
            var r = c.RestSpan;
            var i = 0;
            var outList = new List<int>();
            while (i < r.Length && char.IsAsciiDigit(r[i]))
            {
                outList.Add(r[i] - '0');
                i++;
            }

            if (outList.Count == 0)
            {
                var e = c.Error("expected digits");
                c.Restore(mark);
                return Parsed<Digits>.Fail(e);
            }

            c.Advance(i);
            return Parsed<Digits>.Success(new Digits(outList));
        });

    public static readonly IParse<Bits> Bits = new FuncParse<Bits>(
        c =>
        {
            var mark = c.AbsolutePos;
            var r = c.RestSpan;
            var i = 0;
            var outList = new List<bool>();
            while (i < r.Length)
            {
                switch (r[i])
                {
                    case '#' or '1':
                        outList.Add(true);
                        i++;
                        break;
                    case '.' or '0':
                        outList.Add(false);
                        i++;
                        break;
                    default:
                        i = int.MaxValue;
                        break;
                }

                if (i == int.MaxValue)
                    break;
            }

            if (outList.Count == 0)
            {
                var e = c.Error("expected bits (#. or 10)");
                c.Restore(mark);
                return Parsed<Bits>.Fail(e);
            }

            c.Advance(outList.Count);
            return Parsed<Bits>.Success(new Bits(outList));
        });

    /// <summary>
    /// One cardinal character: N/U/^, S/D/v, E/R/&gt;, W/L/&lt;.
    /// Consumes only that character so glued tokens like <c>R8</c> work.
    /// Unknown char is an empty failure.
    /// </summary>
    public static readonly IParse<Dir> Dir = new FuncParse<Dir>(
        c =>
        {
            if (c.IsEmpty)
                return Parsed<Dir>.Fail(c.Error("expected direction"));
            var ch = c.RestSpan[0];
            if (!DirExtensions.TryFromChar(ch, out var d))
                return Parsed<Dir>.Fail(c.Error($"expected direction, got '{ch}'"));

            c.Advance(1);
            return Parsed<Dir>.Success(d);
        });

    public static readonly IParse<Grid<char>> Board = new FuncParse<Grid<char>>(ParseCharGrid);

    /// <summary>Coordinate pair: <c>3,4</c>, <c>3 4</c>, <c>3;4</c>, <c>(3,4)</c>.</summary>
    public static readonly IParse<Pos> Pos = new FuncParse<Pos>(
        c =>
        {
            var paren = c.StartsWith("(");
            if (paren)
            {
                c.Advance(1);
                c.SkipHSpace();
            }

            return Int.ParseFrom(c).FlatMap(x =>
            {
                c.SkipHSpace();
                if (c.StartsWith(",") || c.StartsWith(";"))
                {
                    c.Advance(1);
                    c.SkipHSpace();
                }

                return Int.ParseFrom(c).FlatMap(y =>
                {
                    if (!paren)
                        return Parsed<Pos>.Success(new Pos(x, y));
                    c.SkipHSpace();
                    return c.ExpectLiteral(")").Map(_ => new Pos(x, y));
                });
            });
        });

    private static Parsed<Grid<char>> ParseCharGrid(Cursor c)
    {
        var start = c.AbsolutePos;
        var text = c.TakeRest();
        if (text.Length == 0)
            return Parsed<Grid<char>>.Success(Grid<char>.Empty);

        var lines = SplitGridLines(text);
        if (lines.Count == 0)
            return Parsed<Grid<char>>.Success(Grid<char>.Empty);

        var width = lines[0].Length;
        for (var i = 1; i < lines.Count; i++)
        {
            if (lines[i].Length == width)
                continue;
            var offset = start;
            for (var k = 0; k < i; k++)
                offset += lines[k].Length + 1;
            c.Restore(Math.Min(offset, c.Limit));
            return Parsed<Grid<char>>.Fail(c.Error(
                $"ragged grid: row {i + 1} has width {lines[i].Length}, expected {width}"));
        }

        return Parsed<Grid<char>>.Success(Grid<char>.FromRows(lines.Select(l => (IEnumerable<char>)l)));
    }

    private static List<string> SplitGridLines(string text)
    {
        var lines = new List<string>();
        var i = 0;
        while (true)
        {
            var nl = text.IndexOf('\n', i);
            if (nl < 0)
            {
                lines.Add(text[i..]);
                break;
            }

            lines.Add(text[i..nl]);
            i = nl + 1;
            if (i == text.Length)
                break;
        }

        return lines;
    }

    private static Parsed<double> ParseDoubleToken(Cursor c)
    {
        var r = c.RestSpan;
        if (r.IsEmpty)
            return Parsed<double>.Fail(c.Error("expected Double"));

        var end = 0;
        if (r[0] is '+' or '-')
            end = 1;
        var startMantissa = end;
        while (end < r.Length && char.IsAsciiDigit(r[end]))
            end++;
        if (end < r.Length && r[end] == '.')
        {
            end++;
            while (end < r.Length && char.IsAsciiDigit(r[end]))
                end++;
        }

        if (end == startMantissa || (end == startMantissa + 1 && r[startMantissa] == '.'))
        {
            return Parsed<double>.Fail(c.Error($"expected Double, got {Cursor.Preview(c.Peek(8), 8)}"));
        }

        if (end < r.Length && r[end] is 'e' or 'E')
        {
            var expMark = end;
            end++;
            if (end < r.Length && r[end] is '+' or '-')
                end++;
            var expDigits = end;
            while (end < r.Length && char.IsAsciiDigit(r[end]))
                end++;
            if (end == expDigits)
                end = expMark;
        }

        var token = r[..end].ToString();
        if (!double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out var v))
        {
            var err = c.Error($"invalid Double: {token}").AsCommitted();
            c.Advance(end);
            return Parsed<double>.Fail(err);
        }

        c.Advance(end);
        return Parsed<double>.Success(v);
    }

    private static Parsed<T> ParseSignedIntegral<T>(
        Cursor c,
        string label,
        Func<string, T?> convert)
        where T : struct
    {
        var r = c.RestSpan;
        if (r.IsEmpty)
            return Parsed<T>.Fail(c.Error($"expected {label}"));

        var end = 0;
        if (r[0] is '+' or '-')
            end = 1;
        var startDigits = end;
        while (end < r.Length && char.IsAsciiDigit(r[end]))
            end++;
        if (end == startDigits)
        {
            return Parsed<T>.Fail(c.Error($"expected {label}, got {Cursor.Preview(c.Peek(8), 8)}"));
        }

        var token = r[..end].ToString();
        var v = convert(token);
        if (v is null)
        {
            var err = c.Error($"invalid {label}: {token}").AsCommitted();
            c.Advance(end);
            return Parsed<T>.Fail(err);
        }

        c.Advance(end);
        return Parsed<T>.Success(v.Value);
    }

    private static IParse<T> Integral<T>(string label, Func<string, T?> convert)
        where T : struct =>
        new FuncParse<T>(c => ParseSignedIntegral(c, label, convert));
}
