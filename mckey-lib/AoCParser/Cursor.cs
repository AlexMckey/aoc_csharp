namespace McKeyLib.AocParse;

/// <summary>
/// Mutable <c>[pos, limit)</c> window into a newline-normalized origin.
/// Sub-parses keep absolute line/column without copying the source.
/// </summary>
public sealed class Cursor
{
    private readonly string _origin;
    private int _pos;
    private readonly int _limit;
    private readonly int _base;

    /// <summary>Full-window cursor; CRLF/CR is normalized once.</summary>
    public Cursor(string input)
    {
        _origin = NormalizeNewlines(input ?? "");
        _pos = 0;
        _limit = _origin.Length;
        _base = 0;
    }

    /// <summary>
    /// Window into an already LF-normalized origin. <paramref name="pos"/> must
    /// lie in <c>[base, limit]</c>; <paramref name="limit"/> must not exceed the origin.
    /// </summary>
    public Cursor(string origin, int pos, int limit)
        : this(origin, pos, limit, pos)
    {
    }

    internal Cursor(string origin, int pos, int limit, int @base)
    {
        ArgumentNullException.ThrowIfNull(origin);
        if (@base < 0)
            throw new ArgumentOutOfRangeException(nameof(@base), "negative cursor base");
        if (@base > pos)
            throw new ArgumentOutOfRangeException(nameof(pos), "cursor position before base");
        if (pos > limit)
            throw new ArgumentOutOfRangeException(nameof(pos), "cursor position after limit");
        if (limit > origin.Length)
            throw new ArgumentOutOfRangeException(nameof(limit), "cursor limit after source end");

        _origin = origin;
        _pos = pos;
        _limit = limit;
        _base = @base;
    }

    /// <summary>Sub-window of an already LF-normalized origin; base is the fragment start.</summary>
    public static Cursor FromWindow(string origin, int from, int until)
    {
        ArgumentNullException.ThrowIfNull(origin);
        var lo = Math.Clamp(from, 0, origin.Length);
        var hi = Math.Clamp(until, lo, origin.Length);
        return new Cursor(origin, lo, hi, lo);
    }

    public string Origin => _origin;

    public int Limit => _limit;

    public int Base => _base;

    public int Remaining => Math.Max(_limit - _pos, 0);

    public ReadOnlySpan<char> RestSpan =>
        _pos >= _limit ? ReadOnlySpan<char>.Empty : _origin.AsSpan(_pos, _limit - _pos);

    public string Rest => _pos >= _limit ? "" : _origin[_pos.._limit];

    public bool IsEmpty => _pos >= _limit;

    public int AbsolutePos => _pos;

    public (int Line, int Col) LineCol => LineColAt(_origin, _pos);

    public ParseError Error(string message) => ErrorAt(_pos, message);

    public ParseError ErrorAt(int absPos, string message)
    {
        var at = Math.Clamp(absPos, _base, _limit);
        return ParseError.At(_origin, at, message);
    }

    public void SkipWs()
    {
        while (_pos < _limit && char.IsWhiteSpace(_origin[_pos]))
            _pos++;
    }

    public void SkipHSpace()
    {
        while (_pos < _limit && (_origin[_pos] == ' ' || _origin[_pos] == '\t'))
            _pos++;
    }

    public void SkipNewlines()
    {
        while (_pos < _limit && _origin[_pos] == '\n')
            _pos++;
    }

    public Parsed<Unit> ExpectHSpace()
    {
        var before = _pos;
        SkipHSpace();
        return _pos == before
            ? Parsed<Unit>.Fail(Error("expected horizontal whitespace"))
            : Parsed<Unit>.Success(default);
    }

    public bool StartsWith(string lit)
    {
        var n = lit.Length;
        return _pos + n <= _limit && string.CompareOrdinal(_origin, _pos, lit, 0, n) == 0;
    }

    public string Peek(int n)
    {
        var count = Math.Min(Math.Max(n, 0), Remaining);
        return count == 0 ? "" : _origin[_pos..(_pos + count)];
    }

    public char CharAt(int rel)
    {
        if (rel < 0 || rel >= Remaining)
            throw new ArgumentOutOfRangeException(nameof(rel), "charAt outside cursor window");
        return _origin[_pos + rel];
    }

    public string SliceString(int relFrom, int relTo)
    {
        if (relFrom < 0 || relTo < relFrom || relTo > Remaining)
            throw new ArgumentOutOfRangeException(nameof(relTo), "sliceString outside cursor window");
        return _origin[(_pos + relFrom)..(_pos + relTo)];
    }

    public Parsed<Unit> ExpectLiteral(string lit)
    {
        if (StartsWith(lit))
        {
            Advance(lit.Length);
            return Parsed<Unit>.Success(default);
        }

        return Parsed<Unit>.Fail(Error(
            $"expected literal {Preview(lit)}, got {Preview(Peek(Math.Max(lit.Length, 8)))}"));
    }

    /// <summary>Word at the current character — no skip.</summary>
    public Parsed<string> TakeWordHere()
    {
        if (IsEmpty || char.IsWhiteSpace(_origin[_pos]))
            return Parsed<string>.Fail(Error("expected word"));

        var start = _pos;
        while (_pos < _limit && !char.IsWhiteSpace(_origin[_pos]))
            _pos++;
        return Parsed<string>.Success(_origin[start.._pos]);
    }

    public Parsed<string> TakeWord()
    {
        var mark = _pos;
        SkipHSpace();
        switch (TakeWordHere())
        {
            case Parsed<string>.Ok ok:
                return ok;
            case Parsed<string>.Err e:
                Restore(mark);
                return e;
            default:
                throw new InvalidOperationException();
        }
    }

    /// <summary>
    /// One physical line; terminator consumed, not kept.
    /// An empty window is a valid blank line.
    /// </summary>
    public Parsed<string> TakeLine()
    {
        if (IsEmpty)
            return Parsed<string>.Success("");

        var start = _pos;
        var nl = _origin.IndexOf('\n', _pos);
        if (nl < 0 || nl >= _limit)
        {
            _pos = _limit;
            return Parsed<string>.Success(_origin[start.._limit]);
        }

        _pos = nl + 1;
        return Parsed<string>.Success(_origin[start..nl]);
    }

    public string TakeRest()
    {
        var r = Rest;
        _pos = _limit;
        return r;
    }

    public Cursor Fork() => new(_origin, _pos, _limit, _base);

    public Cursor Window(int from, int until)
    {
        var lo = Math.Clamp(from, _base, _limit);
        var hi = Math.Clamp(until, lo, _limit);
        return new Cursor(_origin, lo, hi, lo);
    }

    /// <summary>
    /// Move forward by <paramref name="n"/> characters. <paramref name="n"/> must
    /// fit in the remaining window (<c>0 &lt;= n &lt;= Remaining</c>).
    /// </summary>
    public void Advance(int n)
    {
        if (n < 0 || n > Remaining)
            throw new ArgumentOutOfRangeException(nameof(n), "advance outside cursor window");
        _pos += n;
    }

    public void AdvanceToEnd() => _pos = _limit;

    public void Restore(int saved)
    {
        if (saved < _base || saved > _limit)
            throw new ArgumentOutOfRangeException(nameof(saved), "restore out of window");
        _pos = saved;
    }

    public Parsed<string> TakeUntilLiteral(string pat) =>
        TakeUntilWindow(pat).Map(w => w.Rest);

    /// <summary>
    /// Find <paramref name="pat"/> in the window; return a prefix cursor and
    /// advance past the pattern (the stop is consumed). Empty stop is an error.
    /// </summary>
    public Parsed<Cursor> TakeUntilWindow(string pat)
    {
        if (pat.Length == 0)
            return Parsed<Cursor>.Fail(Error("stop literal must be non-empty (use :glued for no separator)"));

        var i = IndexOfInWindow(pat);
        if (i < 0)
        {
            return Parsed<Cursor>.Fail(Error(
                $"expected to find {Preview(pat)} in {Preview(Peek(40), 40)}"));
        }

        var prefix = new Cursor(_origin, _pos, i);
        _pos = i + pat.Length;
        return Parsed<Cursor>.Success(prefix);
    }

    /// <summary>Trailing newlines are allowed (AoC files always end with LF).</summary>
    public Parsed<Unit> ExpectEnd()
    {
        SkipNewlines();
        return IsEmpty
            ? Parsed<Unit>.Success(default)
            : Parsed<Unit>.Fail(Error($"unexpected trailing input: {Preview(Peek(40), 40)}"));
    }

    /// <summary>Nothing may remain, including a trailing newline.</summary>
    public Parsed<Unit> ExpectEndExact() =>
        IsEmpty
            ? Parsed<Unit>.Success(default)
            : Parsed<Unit>.Fail(Error($"unexpected trailing input: {Preview(Peek(40), 40)}"));

    private int IndexOfInWindow(string pat)
    {
        var i = _origin.IndexOf(pat, _pos, StringComparison.Ordinal);
        return i >= 0 && i + pat.Length <= _limit ? i : -1;
    }

    /// <summary>Single CRLF/CR → LF conversion used by every parse path.</summary>
    public static string NormalizeNewlines(string s)
    {
        if (s.IndexOf('\r') < 0)
            return s;
        return s.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
    }

    public static string Preview(string s, int max = 16)
    {
        s ??= "";
        var take = Math.Min(s.Length, max);
        var sb = new System.Text.StringBuilder(take + 4);
        sb.Append('"');
        for (var i = 0; i < take; i++)
        {
            var ch = s[i];
            switch (ch)
            {
                case '\n':
                    sb.Append("\\n");
                    break;
                case '\r':
                    sb.Append("\\r");
                    break;
                case '\t':
                    sb.Append("\\t");
                    break;
                case '\\':
                    sb.Append("\\\\");
                    break;
                case '"':
                    sb.Append("\\\"");
                    break;
                default:
                    if (char.IsControl(ch))
                        sb.Append($"\\u{(int)ch:x4}");
                    else
                        sb.Append(ch);
                    break;
            }
        }

        if (s.Length > max)
            sb.Append('…');
        sb.Append('"');
        return sb.ToString();
    }

    public static (int Line, int Col) LineColAt(string s, int index)
    {
        var end = Math.Clamp(index, 0, s.Length);
        var line = 1;
        var col = 1;
        for (var i = 0; i < end; i++)
        {
            if (s[i] == '\n')
            {
                line++;
                col = 1;
            }
            else
            {
                col++;
            }
        }

        return (line, col);
    }
}

public readonly struct Unit
{
    public override string ToString() => "";
}
