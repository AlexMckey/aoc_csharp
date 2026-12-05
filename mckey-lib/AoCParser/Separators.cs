namespace McKeyLib.AocParse;

/// <summary>
/// How a collection window is split. Closed language used by
/// <c>{field:spec}</c>, <see cref="AoCParserExtensions.SepBy{T}(IParse{T}, string)"/>,
/// and the Layer-1 ladder.
/// Named specs drop empty chunks. Quoted / other literals are exact and keep empties.
/// </summary>
public abstract record Sep
{
    /// <summary>
    /// Exact string. Empty chunks are kept unless <paramref name="DropEmpty"/> is true.
    /// <paramref name="PadHws"/> trims one run of spaces/tabs from each chunk edge (Layer-1 comma).
    /// </summary>
    public sealed record Exact(string Value, bool DropEmpty = false, bool PadHws = false) : Sep;

    /// <summary>A run of horizontal whitespace (space / tab). Empty chunks are dropped.</summary>
    public sealed record Hws : Sep
    {
        public static readonly Hws Instance = new();
    }

    /// <summary>One newline. Interior empty lines are kept unless <paramref name="DropEmpty"/>.</summary>
    public sealed record Newline(bool DropEmpty) : Sep;

    /// <summary>
    /// Blank line: a run of two or more LFs. Extra LFs are part of the separator,
    /// so <c>DropEmpty = false</c> does not invent interior empty blocks.
    /// </summary>
    public sealed record Blank(bool DropEmpty) : Sep;

    /// <summary>No split: repeat the element parser. Newlines between items are skipped.</summary>
    public sealed record Glued : Sep
    {
        public static readonly Glued Instance = new();
    }

    public bool DropsEmpty => this switch
    {
        Exact(_, var drop, _) => drop,
        Hws => true,
        Newline(var drop) => drop,
        Blank(var drop) => drop,
        Glued => false,
        _ => false,
    };

    public Sep WithDropEmpty(bool drop) => this switch
    {
        Exact(var value, _, var pad) => new Exact(value, drop, pad),
        Newline => new Newline(drop),
        Blank => new Blank(drop),
        var other => other,
    };

    /// <summary>Canonical string used in errors and <see cref="Choose(string)"/>.</summary>
    public string Key => this switch
    {
        Exact(var value, _, _) => value,
        Hws => "hws",
        Newline(true) => "line",
        Newline => "\n",
        Blank(true) => "blocks",
        Blank => "\n\n",
        Glued => "glued",
        _ => "?",
    };

    /// <summary>
    /// Named spec <c>:comma</c> — comma-separated chunks with optional spaces/tabs
    /// around every chunk, including the start and end of the collection.
    /// </summary>
    public static readonly Exact Comma = new(",", PadHws: true);

    /// <summary>Named spec <c>:line</c> — newline, empty lines dropped.</summary>
    public static readonly Newline Line = new(true);

    /// <summary>Named spec <c>:blocks</c> — blank line, empty blocks dropped.</summary>
    public static readonly Blank Blocks = new(true);

    /// <summary>Strongest-to-weakest separators for type-driven <c>List&lt;A&gt;</c> (glued is the fallback).</summary>
    public static readonly IReadOnlyList<Sep> Ladder =
    [
        Blocks,
        Line,
        Comma,
        Hws.Instance,
    ];

    public static bool TryParseSpec(string raw, out Sep sep, out string error)
    {
        sep = Hws.Instance;
        error = "";
        if (raw.Length == 0)
        {
            error = "empty separator after ':' (use :glued, :hws, :line, :blocks, :comma, or a literal)";
            return false;
        }

        if (raw[0] is '\'' or '"')
        {
            if (!TryReadQuoted(raw, raw[0], out var inner, out error))
                return false;
            if (inner.Length == 0)
            {
                error = "empty quoted separator (use :glued)";
                return false;
            }

            sep = new Exact(inner);
            return true;
        }

        return TryParseBare(raw, out sep, out error);
    }

    public static bool TryParseBare(string raw, out Sep sep, out string error)
    {
        error = "";
        switch (raw)
        {
            case "hws":
                sep = Hws.Instance;
                return true;
            case "line":
                sep = new Newline(true);
                return true;
            case "blocks":
                sep = new Blank(true);
                return true;
            case "glued":
                sep = Glued.Instance;
                return true;
            case "comma":
                sep = Comma;
                return true;
            case "ws" or "nl" or "lines" or "blank":
                sep = Hws.Instance;
                error =
                    $"'{raw}' is not a separator spec; use :hws, :line, :blocks, :glued, :comma, or a quoted/exact literal";
                return false;
            default:
                sep = new Exact(raw);
                return true;
        }
    }

    /// <summary>Strongest ladder separator present in an already LF-normalized core fragment.</summary>
    public static Sep Choose(string core) => Choose(core, 0, core.Length);

    public static Sep Choose(string origin, int from, int until)
    {
        if (ContainsAt(origin, from, until, '\n', '\n'))
            return new Blank(true);
        if (ContainsChar(origin, from, until, '\n'))
            return new Newline(true);
        if (ContainsChar(origin, from, until, ','))
            return Comma;
        if (ExistsHSpace(origin, from, until))
            return Hws.Instance;
        return Glued.Instance;
    }

    public static int StripTrailingLFs(string origin, int from, int until)
    {
        var end = until;
        while (end > from && origin[end - 1] == '\n')
            end--;
        return end;
    }

    public static string StripTrailingLFs(string s)
    {
        var end = StripTrailingLFs(s, 0, s.Length);
        return end == s.Length ? s : s[..end];
    }

    /// <summary>
    /// Half-open <c>[from, until)</c> ranges. <paramref name="origin"/> must already be LF-normalized.
    /// </summary>
    public static List<(int Lo, int Hi)> SplitRanges(string origin, int from, int until, Sep sep) =>
        sep switch
        {
            Glued => until > from ? [(from, until)] : [],
            Hws => SplitHws(origin, from, until),
            Newline(var drop) => SplitNewline(origin, from, until, drop),
            Blank(var drop) => SplitBlank(origin, from, until, drop),
            Exact(var value, var drop, var pad) => SplitExact(origin, from, until, value, drop, pad),
            _ => [],
        };

    public static string Explain(string input)
    {
        var core = StripTrailingLFs(Cursor.NormalizeNewlines(input));
        var selected = Choose(core);
        var present = new List<string>();
        foreach (var s in Ladder)
        {
            var found = s switch
            {
                Hws => ExistsHSpace(core, 0, core.Length),
                Newline => core.Contains('\n'),
                Blank => core.Contains("\n\n", StringComparison.Ordinal),
                Exact(var v, _, _) => core.Contains(v, StringComparison.Ordinal),
                Glued => false,
                _ => false,
            };
            if (found)
                present.Add(Cursor.Preview(s.Key));
        }

        return
            $"selected separator: {Cursor.Preview(selected.Key)}\ncandidates found: [{string.Join(", ", present)}]";
    }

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

    private static bool ExistsHSpace(string origin, int from, int until)
    {
        for (var i = from; i < until; i++)
        {
            if (IsHSpace(origin[i]))
                return true;
        }

        return false;
    }

    internal static bool IsHSpace(char ch) => ch is ' ' or '\t';

    private static List<(int Lo, int Hi)> SplitHws(string origin, int from, int until)
    {
        var outList = new List<(int, int)>();
        var i = from;
        while (i < until)
        {
            while (i < until && IsHSpace(origin[i]))
                i++;
            if (i < until)
            {
                var start = i;
                while (i < until && !IsHSpace(origin[i]))
                    i++;
                outList.Add((start, i));
            }
        }

        return outList;
    }

    private static List<(int Lo, int Hi)> SplitNewline(string origin, int from, int until, bool dropEmpty)
    {
        var outList = new List<(int, int)>();
        var i = from;
        while (i <= until)
        {
            var nl = origin.IndexOf('\n', i);
            var end = nl < 0 || nl >= until ? until : nl;
            if (!dropEmpty || end > i)
                outList.Add((i, end));
            i = nl < 0 || nl >= until ? until + 1 : nl + 1;
        }

        return outList;
    }

    private static List<(int Lo, int Hi)> SplitBlank(string origin, int from, int until, bool dropEmpty)
    {
        var outList = new List<(int, int)>();
        var i = from;
        while (i <= until)
        {
            var blank = IndexOfBlankLine(origin, i, until);
            var end = blank < 0 ? until : blank;
            if (!dropEmpty || end > i)
                outList.Add((i, end));
            if (blank < 0)
            {
                i = until + 1;
            }
            else
            {
                var j = blank;
                while (j < until && origin[j] == '\n')
                    j++;
                i = j;
            }
        }

        return outList;
    }

    private static List<(int Lo, int Hi)> SplitExact(
        string origin,
        int from,
        int until,
        string value,
        bool dropEmpty,
        bool padHws)
    {
        var outList = new List<(int, int)>();
        var n = value.Length;
        if (n == 0)
        {
            var (lo, hi) = TrimHws(origin, from, until, padHws);
            if (!dropEmpty || hi > lo)
                outList.Add((lo, hi));
        }
        else
        {
            var i = from;
            while (i <= until)
            {
                var found = origin.IndexOf(value, i, StringComparison.Ordinal);
                var inWindow = found >= 0 && found + n <= until;
                var end = inWindow ? found : until;
                var (lo, hi) = TrimHws(origin, i, end, padHws);
                if (!dropEmpty || hi > lo)
                    outList.Add((lo, hi));
                i = inWindow ? found + n : until + 1;
            }
        }

        return outList;
    }

    private static (int Lo, int Hi) TrimHws(string origin, int from, int until, bool pad)
    {
        if (!pad)
            return (from, until);
        var lo = from;
        var hi = until;
        while (lo < hi && IsHSpace(origin[lo]))
            lo++;
        while (hi > lo && IsHSpace(origin[hi - 1]))
            hi--;
        return (lo, hi);
    }

    private static int IndexOfBlankLine(string s, int from, int until)
    {
        var i = from;
        while (i + 1 < until)
        {
            if (s[i] == '\n' && s[i + 1] == '\n')
                return i;
            i++;
        }

        return -1;
    }

    private static bool TryReadQuoted(string raw, char q, out string value, out string error)
    {
        value = "";
        error = "";
        if (raw.Length < 2 || raw[0] != q)
        {
            error = $"expected {q}-quoted separator";
            return false;
        }

        var sb = new System.Text.StringBuilder();
        var i = 1;
        var closed = false;
        while (i < raw.Length && !closed)
        {
            var c = raw[i];
            if (c == q)
            {
                closed = true;
                i++;
            }
            else if (c == '\\' && i + 1 < raw.Length)
            {
                var esc = raw[i + 1];
                switch (esc)
                {
                    case 'n':
                        sb.Append('\n');
                        i += 2;
                        break;
                    case 't':
                        sb.Append('\t');
                        i += 2;
                        break;
                    case 'r':
                        error =
                            "\\r separator is unavailable because input newlines are normalized to \\n";
                        return false;
                    case '\\':
                        sb.Append('\\');
                        i += 2;
                        break;
                    case var qesc when qesc == q:
                        sb.Append(qesc);
                        i += 2;
                        break;
                    default:
                        error = $"unknown escape '\\{esc}' in quoted separator (use \\n, \\t, \\\\ )";
                        return false;
                }
            }
            else
            {
                sb.Append(c);
                i++;
            }
        }

        if (!closed)
        {
            error = $"unclosed {q}-quoted separator";
            return false;
        }

        if (i != raw.Length)
        {
            error = $"trailing junk after separator: '{raw[i..]}'";
            return false;
        }

        value = sb.ToString();
        return true;
    }
}

/// <summary>Newline helpers shared with <see cref="Cursor"/>.</summary>
public static class Separators
{
    public static string NormalizeNl(string s) => Cursor.NormalizeNewlines(s);

    public static string StripTrailingNewlines(string s) => Sep.StripTrailingLFs(s);

    public static string Choose(string s) => Sep.Choose(Cursor.NormalizeNewlines(s)).Key;

    public static string Explain(string s) => Sep.Explain(s);
}
