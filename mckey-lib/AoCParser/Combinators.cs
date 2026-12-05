using System.Text.RegularExpressions;
using McKeyLib.Grid;

namespace McKeyLib.AocParse;

internal static class Combinators
{
    public static IParse<T> Field<T>(string name, IParse<T> p) =>
        new FuncParse<T>(
            c => p.ParseFrom(c) switch
            {
                Parsed<T>.Ok ok => ok,
                Parsed<T>.Err err => Parsed<T>.Fail(err.Error.InField(name)),
                _ => throw new InvalidOperationException(),
            });

    /// <summary>Optional horizontal whitespace (template <c>~</c>).</summary>
    public static readonly IParse<Unit> SoftWs = AoCParser.From(
        c =>
        {
            c.SkipHSpace();
            return Parsed<Unit>.Success(default);
        });

    public static readonly IParse<Unit> DiscardWord = AoCParser.From(
        c => c.TakeWord().Map(_ => default(Unit)));

    public static IParse<Unit> DiscardUntilReady<T>(IParse<T> p) =>
        AoCParser.From(
            c =>
            {
                var guard = 0;
                var limit = c.Remaining + 1;
                ParseError? err = null;
                var done = false;
                while (!done && guard < limit)
                {
                    guard++;
                    var trial = c.Fork();
                    switch (p.ParseFrom(trial))
                    {
                        case Parsed<T>.Ok:
                            done = true;
                            break;
                        case Parsed<T>.Err e:
                            if (c.IsEmpty)
                            {
                                err = e.Error;
                                done = true;
                            }
                            else
                            {
                                c.Advance(1);
                            }

                            break;
                    }
                }

                return err is not null ? Parsed<Unit>.Fail(err) : Parsed<Unit>.Success(default);
            });

    public static IParse<List<T>> SepBy<T>(IParse<T> p, string spec)
    {
        if (!Sep.TryParseSpec(spec, out var sep, out var err))
            return SpecError<List<T>>(err);
        return SepBy(p, sep);
    }

    public static IParse<List<T>> SepBy<T>(IParse<T> p, string spec, bool dropEmpty)
    {
        if (!Sep.TryParseSpec(spec, out var sep, out var err))
            return SpecError<List<T>>(err);
        return SepBySep(p, sep.WithDropEmpty(dropEmpty));
    }

    public static IParse<List<T>> SepBy<T>(IParse<T> p, Sep sep) =>
        sep is Sep.Exact { Value: "" }
            ? SpecError<List<T>>("empty separator (use Sep.Glued)")
            : SepBySep(p, sep);

    public static IParse<List<T>> SepBy1<T>(IParse<T> p, string spec)
    {
        if (!Sep.TryParseSpec(spec, out var sep, out var err))
            return SpecError<List<T>>(err);
        return SepBy1(p, sep);
    }

    public static IParse<List<T>> SepBy1<T>(IParse<T> p, string spec, bool dropEmpty)
    {
        if (!Sep.TryParseSpec(spec, out var sep, out var err))
            return SpecError<List<T>>(err);
        return SepBy1Sep(p, sep.WithDropEmpty(dropEmpty));
    }

    public static IParse<List<T>> SepBy1<T>(IParse<T> p, Sep sep) =>
        sep is Sep.Exact { Value: "" }
            ? SpecError<List<T>>("empty separator (use Sep.Glued)")
            : SepBy1Sep(p, sep);

    private static IParse<List<T>> SepBy1Sep<T>(IParse<T> p, Sep sep) =>
        new FuncParse<List<T>>(
            c =>
            {
                var mark = c.AbsolutePos;
                return SepBySep(p, sep).ParseFrom(c).FlatMap(xs =>
                {
                    if (xs.Count != 0)
                        return Parsed<List<T>>.Success(xs);
                    c.Restore(mark);
                    return Parsed<List<T>>.Fail(c.Error("expected at least one element"));
                });
            });

    private static IParse<A> SpecError<A>(string msg) =>
        AoCParser.From<A>(c => Parsed<A>.Fail(c.Error(msg)));

    private static IParse<List<T>> SepBySep<T>(IParse<T> p, Sep sep) =>
        sep is Sep.Glued
            ? Glued(p)
            : new FuncParse<List<T>>(
                c => SplitAndCollect(c, sep, p, i => $"[{i}]"));

    /// <summary>Repeat <paramref name="p"/> with no separator. Newlines between items are skipped.</summary>
    public static IParse<List<T>> Glued<T>(IParse<T> p) =>
        new FuncParse<List<T>>(
            c =>
            {
                var outList = new List<T>();
                var i = 0;
                while (!c.IsEmpty)
                {
                    var beforeSkip = c.AbsolutePos;
                    c.SkipNewlines();
                    if (c.IsEmpty)
                        break;

                    var mark = c.AbsolutePos;
                    switch (p.ParseFrom(c))
                    {
                        case Parsed<T>.Ok when c.AbsolutePos == mark:
                            c.Restore(beforeSkip);
                            return Parsed<List<T>>.Success(outList);
                        case Parsed<T>.Ok ok:
                            outList.Add(ok.Value);
                            i++;
                            break;
                        case Parsed<T>.Err e:
                            if (c.AbsolutePos == mark)
                                c.Restore(beforeSkip);
                            var labeled = e.Error.InField($"[{i}]");
                            var committed = labeled.Committed || c.AbsolutePos > beforeSkip
                                ? labeled.AsCommitted()
                                : labeled;
                            return Parsed<List<T>>.Fail(committed);
                    }
                }

                return Parsed<List<T>>.Success(outList);
            });

    public static IParse<List<T>> SepUntil<T>(string spec, string stop, IParse<T> p) =>
        new FuncParse<List<T>>(
            c => c.TakeUntilWindow(stop) switch
            {
                Parsed<Cursor>.Err e => e.Error is var err
                    ? Parsed<List<T>>.Fail(err)
                    : throw new InvalidOperationException(),
                Parsed<Cursor>.Ok frag =>
                    SepBy(p, spec).ParseFrom(frag.Value).FlatMap(xs =>
                            frag.Value.ExpectEndExact().Map(_ => xs))
                        .CommitIfErr(),
                _ => throw new InvalidOperationException(),
            });

    public static IParse<List<T>> Lines<T>(IParse<T> p) =>
        new FuncParse<List<T>>(
            c => SplitAndCollect(c, Sep.Line, p, i => $"line[{i}]"));

    public static IParse<List<T>> Lines1<T>(IParse<T> p) =>
        new FuncParse<List<T>>(
            c =>
            {
                var mark = c.AbsolutePos;
                return Lines(p).ParseFrom(c).FlatMap(xs =>
                {
                    if (xs.Count != 0)
                        return Parsed<List<T>>.Success(xs);
                    c.Restore(mark);
                    return Parsed<List<T>>.Fail(c.Error("expected at least one line"));
                });
            });

    public static IParse<List<T>> Blocks<T>(IParse<T> p) =>
        new FuncParse<List<T>>(
            c => SplitAndCollect(c, Sep.Blocks, p, i => $"block[{i}]"));

    public static IParse<List<T>> Blocks1<T>(IParse<T> p) =>
        new FuncParse<List<T>>(
            c =>
            {
                var mark = c.AbsolutePos;
                return Blocks(p).ParseFrom(c).FlatMap(xs =>
                {
                    if (xs.Count != 0)
                        return Parsed<List<T>>.Success(xs);
                    c.Restore(mark);
                    return Parsed<List<T>>.Fail(c.Error("expected at least one block"));
                });
            });

    public static IParse<(List<TBody> Body, TLast Last)> LeadingBlocks<TBody, TLast>(
        IParse<TBody> body,
        IParse<TLast> last) =>
        new FuncParse<(List<TBody>, TLast)>(
            c =>
            {
                var start = c.AbsolutePos;
                var end = c.Limit;
                var origin = c.Origin;
                var coreEnd = Sep.StripTrailingLFs(origin, start, end);
                var ranges = Sep.SplitRanges(origin, start, coreEnd, Sep.Blocks);
                c.AdvanceToEnd();
                if (ranges.Count == 0)
                    return Parsed<(List<TBody>, TLast)>.Fail(c.Error("expected at least one block"));
                var bodies = new List<TBody>(ranges.Count - 1);
                for (var i = 0; i < ranges.Count - 1; i++)
                {
                    var (lo, hi) = ranges[i];
                    switch (body.ParseWindow(origin, lo, hi))
                    {
                        case Parsed<TBody>.Ok ok:
                            bodies.Add(ok.Value);
                            break;
                        case Parsed<TBody>.Err err:
                            c.Restore(start);
                            return Parsed<(List<TBody>, TLast)>.Fail(err.Error.InField($"block[{i}]"));
                    }
                }

                var (l0, l1) = ranges[^1];
                return last.ParseWindow(origin, l0, l1) switch
                {
                    Parsed<TLast>.Ok ok => Parsed<(List<TBody>, TLast)>.Success((bodies, ok.Value)),
                    Parsed<TLast>.Err err => Parsed<(List<TBody>, TLast)>.Fail(
                        err.Error.InField($"block[{ranges.Count - 1}]")),
                    _ => throw new InvalidOperationException(),
                };
            });

    public static IParse<List<T>> Many<T>(IParse<T> p) =>
        new FuncParse<List<T>>(
            c =>
            {
                var outList = new List<T>();
                while (!c.IsEmpty)
                {
                    var mark = c.AbsolutePos;
                    switch (p.ParseFrom(c))
                    {
                        case Parsed<T>.Ok when c.AbsolutePos == mark:
                            return Parsed<List<T>>.Success(outList);
                        case Parsed<T>.Ok ok:
                            outList.Add(ok.Value);
                            break;
                        case Parsed<T>.Err e when c.AbsolutePos == mark && !e.Error.Committed:
                            return Parsed<List<T>>.Success(outList);
                        case Parsed<T>.Err e:
                            return Parsed<List<T>>.Fail(e.Error.AsCommitted());
                    }
                }

                return Parsed<List<T>>.Success(outList);
            });

    public static IParse<List<T>> Many1<T>(IParse<T> p) =>
        new FuncParse<List<T>>(
            c => Many(p).ParseFrom(c).FlatMap(xs =>
                xs.Count == 0
                    ? Parsed<List<T>>.Fail(c.Error("expected at least one element"))
                    : Parsed<List<T>>.Success(xs)));

    public static IParse<T?> Opt<T>(IParse<T> p) =>
        new FuncParse<T?>(
            c =>
            {
                var mark = c.AbsolutePos;
                return p.ParseFrom(c) switch
                {
                    Parsed<T>.Ok ok => Parsed<T?>.Success(ok.Value),
                    Parsed<T>.Err e when IsEmptyFailure(c, mark, e.Error) => Parsed<T?>.Success(default),
                    Parsed<T>.Err e => Parsed<T?>.Fail(e.Error),
                    _ => throw new InvalidOperationException(),
                };
            });

    public static IParse<T> Either<T>(IParse<T> left, IParse<T> right) =>
        new FuncParse<T>(
            c =>
            {
                var mark = c.AbsolutePos;
                switch (left.ParseFrom(c))
                {
                    case Parsed<T>.Ok ok:
                        return ok;
                    case Parsed<T>.Err e1 when !IsEmptyFailure(c, mark, e1.Error):
                        return e1;
                    case Parsed<T>.Err e1:
                        return right.ParseFrom(c) switch
                        {
                            Parsed<T>.Ok ok => ok,
                            Parsed<T>.Err e2 => Parsed<T>.Fail(ParseError.Merge(e1.Error, e2.Error)),
                            _ => throw new InvalidOperationException(),
                        };
                    default:
                        throw new InvalidOperationException();
                }
            });

    public static IParse<T> Attempt<T>(IParse<T> p) =>
        new FuncParse<T>(
            c =>
            {
                var mark = c.AbsolutePos;
                return p.ParseFrom(c) switch
                {
                    Parsed<T>.Ok ok => ok,
                    Parsed<T>.Err e =>
                        RestoreFail<T>(c, mark, e.Error.AsEmpty()),
                    _ => throw new InvalidOperationException(),
                };
            });

    public static IParse<T> Cut<T>(IParse<T> p) =>
        new FuncParse<T>(
            c => p.ParseFrom(c) switch
            {
                Parsed<T>.Ok ok => ok,
                Parsed<T>.Err e => Parsed<T>.Fail(e.Error.AsCommitted()),
                _ => throw new InvalidOperationException(),
            });

    public static IParse<List<T>> Words<T>(IParse<T> p) => SepBy(p, Sep.Hws.Instance);

    public static IParse<List<T>> Csv<T>(IParse<T> p) => SepBy(p, Sep.Comma);

    public static IParse<(T, T)> Pair<T>(IParse<T> p, string sep = "\n") =>
        new FuncParse<(T, T)>(
            c =>
            {
                var start = c.AbsolutePos;
                var end = c.Limit;
                var origin = c.Origin;
                var coreEnd = Sep.StripTrailingLFs(origin, start, end);
                var spec = !Sep.TryParseSpec(sep, out var parsed, out _)
                    ? new Sep.Exact(sep)
                    : parsed;
                var chosen = ContainsSep(origin, start, coreEnd, spec)
                    ? spec
                    : Sep.Choose(origin, start, coreEnd);
                var ranges = Sep.SplitRanges(origin, start, coreEnd, chosen);
                if (ranges.Count != 2)
                {
                    return Parsed<(T, T)>.Fail(c.Error(
                        $"expected exactly 2 parts separated by {Cursor.Preview(sep)}, got {ranges.Count}"));
                }

                c.AdvanceToEnd();
                var (a0, a1) = ranges[0];
                var (b0, b1) = ranges[1];
                return p.ParseWindow(origin, a0, a1).FlatMap(x =>
                    p.ParseWindow(origin, b0, b1).Map(y => (x, y)));
            });

    public static IParse<Unit> Lit(string s) =>
        AoCParser.From(
            c => s.Length == 0 ? Parsed<Unit>.Success(default) : c.ExpectLiteral(s));

    public static IParse<T> ValueUntil<T>(string stop, IParse<T> p) =>
        AoCParser.From(
            c => c.TakeUntilWindow(stop) switch
            {
                Parsed<Cursor>.Err e => Parsed<T>.Fail(e.Error),
                Parsed<Cursor>.Ok frag =>
                    p.ParseFrom(frag.Value).FlatMap(v => frag.Value.ExpectEndExact().Map(_ => v))
                        .CommitIfErr(),
                _ => throw new InvalidOperationException(),
            });

    public static IParse<Unit> DiscardUntil(string stop) =>
        AoCParser.From<Unit>(c => c.TakeUntilLiteral(stop).Map(_ => default(Unit)));

    public static readonly IParse<Unit> End = AoCParser.From(c => c.ExpectEnd());

    public static IParse<string> Regex(string pattern, string expected)
    {
        var re = new Regex(pattern, RegexOptions.Compiled);
        return AoCParser.From<string>(c =>
        {
            var m = re.Match(c.Origin, c.AbsolutePos, c.Remaining);
            if (!m.Success || m.Index != c.AbsolutePos)
                return Parsed<string>.Fail(c.Error($"expected {expected}"));
            if (m.Length == 0)
                return Parsed<string>.Fail(c.Error($"regex for {expected} matched an empty string"));
            var token = m.Value;
            c.Advance(m.Length);
            return Parsed<string>.Success(token);
        });
    }

    public static IParse<List<T>> Extract<T>(Regex regex, IParse<T> p) =>
        AoCParser.From<List<T>>(c =>
        {
            var start = c.AbsolutePos;
            var origin = c.Origin;
            var text = origin;
            var matcher = regex.Match(text, start, c.Limit - start);
            var ranges = new List<(int Lo, int Hi)>();
            while (matcher.Success)
            {
                if (matcher.Length == 0)
                {
                    return Parsed<List<T>>.Fail(
                        c.ErrorAt(matcher.Index, "extract regex matched an empty string"));
                }

                ranges.Add((matcher.Index, matcher.Index + matcher.Length));
                matcher = matcher.NextMatch();
            }

            var collected = CollectWindows(p, origin, ranges, i => $"extract[{i}]");
            switch (collected)
            {
                case Parsed<List<T>>.Ok ok:
                    c.AdvanceToEnd();
                    return ok;
                case Parsed<List<T>>.Err err:
                    c.Restore(start);
                    return Parsed<List<T>>.Fail(err.Error.AsCommitted());
                default:
                    throw new InvalidOperationException();
            }
        });

    private static readonly Regex NumRegex = new(@"-?\d+", RegexOptions.Compiled);

    public static readonly IParse<List<int>> Ints = Extract(NumRegex, Primitives.Int);
    public static readonly IParse<List<long>> Longs = Extract(NumRegex, Primitives.Long);

    public static IParse<Grid<int>> DigitGrid(int width, int height) =>
        new FuncParse<Grid<int>>(
            c =>
            {
                var cells = new int[checked(width * height)];
                for (var i = 0; i < cells.Length; i++)
                {
                    c.SkipWs();
                    if (c.IsEmpty)
                    {
                        return Parsed<Grid<int>>.Fail(c.Error(
                            $"expected {width}×{height} digits, got {i}"));
                    }

                    var ch = c.RestSpan[0];
                    if (!char.IsAsciiDigit(ch))
                    {
                        return Parsed<Grid<int>>.Fail(c.Error($"expected digit, got '{ch}'"));
                    }

                    cells[i] = ch - '0';
                    c.Advance(1);
                }

                return Parsed<Grid<int>>.Success(Grid<int>.FromValues(width, height, cells));
            });

    public static IParse<TOut> FlatMap<T, TOut>(IParse<T> parser, Func<T, IParse<TOut>> f) =>
        new FuncParse<TOut>(c => parser.ParseFrom(c).FlatMap(a => f(a).ParseFrom(c)));

    public static IParse<(TA, TB)> Zip<TA, TB>(IParse<TA> left, IParse<TB> right) =>
        FlatMap(left, a => right.Map(b => (a, b)));

    public static IParse<TB> ThenKeep<TA, TB>(IParse<TA> left, IParse<TB> right) =>
        FlatMap(left, _ => right);

    public static IParse<TA> KeepThen<TA, TB>(IParse<TA> left, IParse<TB> right) =>
        FlatMap(left, a => right.Map(_ => a));

    public static IParse<T> Between<T, TOpen, TClose>(IParse<T> inner, IParse<TOpen> open, IParse<TClose> close) =>
        ThenKeep(open, KeepThen(inner, close));

    public static IParse<TOut> EMap<T, TOut>(IParse<T> parser, Func<T, Parsed<TOut>> f) =>
        new FuncParse<TOut>(
            c =>
            {
                var mark = c.AbsolutePos;
                return parser.ParseFrom(c).FlatMap(value => f(value) switch
                {
                    Parsed<TOut>.Ok ok => ok,
                    Parsed<TOut>.Err e => Parsed<TOut>.Fail(e.Error.PositionedIfDetached(c.Origin, mark)),
                    _ => throw new InvalidOperationException(),
                });
            });

    /// <summary>Convert a successful value. Failure message is attached to the start of this token.</summary>
    public static IParse<TOut> Validate<T, TOut>(IParse<T> parser, Func<T, Result<TOut>> f) =>
        new FuncParse<TOut>(
            c =>
            {
                var mark = c.AbsolutePos;
                return parser.ParseFrom(c).FlatMap(value => f(value) switch
                {
                    Result<TOut>.Ok ok => Parsed<TOut>.Success(ok.Value),
                    Result<TOut>.Err err => Parsed<TOut>.Fail(c.ErrorAt(mark, err.Message)),
                    _ => throw new InvalidOperationException(),
                });
            });

    internal static Parsed<List<T>> SplitAndCollect<T>(
        Cursor c,
        Sep sep,
        IParse<T> p,
        Func<int, string> path)
    {
        var start = c.AbsolutePos;
        var end = c.Limit;
        var origin = c.Origin;
        var coreEnd = Sep.StripTrailingLFs(origin, start, end);
        var ranges = Sep.SplitRanges(origin, start, coreEnd, sep);
        switch (CollectWindows(p, origin, ranges, path))
        {
            case Parsed<List<T>>.Ok ok:
                c.AdvanceToEnd();
                return ok;
            case Parsed<List<T>>.Err err:
                c.Restore(start);
                var started = err.Error.Committed || ranges.Exists(r => r.Hi > r.Lo);
                return Parsed<List<T>>.Fail(started ? err.Error.AsCommitted() : err.Error);
            default:
                throw new InvalidOperationException();
        }
    }

    internal static Parsed<List<T>> CollectWindows<T>(
        IParse<T> p,
        string origin,
        List<(int Lo, int Hi)> ranges,
        Func<int, string> path)
    {
        var acc = new List<T>(ranges.Count);
        for (var i = 0; i < ranges.Count; i++)
        {
            var (lo, hi) = ranges[i];
            switch (p.ParseWindow(origin, lo, hi))
            {
                case Parsed<T>.Ok ok:
                    acc.Add(ok.Value);
                    break;
                case Parsed<T>.Err err:
                    return Parsed<List<T>>.Fail(err.Error.InField(path(i)));
            }
        }

        return Parsed<List<T>>.Success(acc);
    }

    internal static string LadderHint(Sep sep) =>
        $"separator {Cursor.Preview(sep.Key)} was selected by Layer 1; consider List<List<_>> / List<(_, _)> or explicit .SepBy(...)";

    internal static bool IsEmptyFailure(Cursor c, int mark, ParseError e) =>
        !e.Committed && c.AbsolutePos == mark;

    private static Parsed<T> RestoreFail<T>(Cursor c, int mark, ParseError error)
    {
        c.Restore(mark);
        return Parsed<T>.Fail(error);
    }

    private static bool ContainsSep(string origin, int from, int until, Sep sep) =>
        sep switch
        {
            Sep.Hws => ExistsHSpace(origin, from, until),
            Sep.Newline => ContainsChar(origin, from, until, '\n'),
            Sep.Blank => ContainsAt(origin, from, until, '\n', '\n'),
            Sep.Exact(var v, _, _) => ContainsExact(origin, from, until, v),
            Sep.Glued => false,
            _ => false,
        };

    private static bool ContainsChar(string origin, int from, int until, char ch)
    {
        var i = origin.IndexOf(ch, from);
        return i >= 0 && i < until;
    }

    private static bool ContainsAt(string origin, int from, int until, char a, char b)
    {
        for (var i = from; i + 1 < until; i++)
        {
            if (origin[i] == a && origin[i + 1] == b)
                return true;
        }

        return false;
    }

    private static bool ContainsExact(string origin, int from, int until, string value)
    {
        if (value.Length == 0)
            return true;
        var i = origin.IndexOf(value, from, StringComparison.Ordinal);
        return i >= 0 && i + value.Length <= until;
    }

    private static bool ExistsHSpace(string origin, int from, int until)
    {
        for (var i = from; i < until; i++)
        {
            if (Sep.IsHSpace(origin[i]))
                return true;
        }

        return false;
    }
}

internal static class ParsedCommit
{
    public static Parsed<T> CommitIfErr<T>(this Parsed<T> parsed) => parsed switch
    {
        Parsed<T>.Ok ok => ok,
        Parsed<T>.Err e => Parsed<T>.Fail(e.Error.AsCommitted()),
        _ => throw new InvalidOperationException(),
    };
}

/// <summary>Lightweight success/failure used by <c>Validate</c>.</summary>
public abstract record Result<T>
{
    public sealed record Ok(T Value) : Result<T>;
    public sealed record Err(string Message) : Result<T>;

    public static Result<T> Success(T value) => new Ok(value);
    public static Result<T> Fail(string message) => new Err(message);
}
