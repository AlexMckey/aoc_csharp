namespace McKeyLib.AocParse;

/// <summary>
/// Parse failure. Line, column, and snippet are computed only when shown.
/// <see cref="Source"/> is <c>null</c> for a detached semantic error
/// (<c>new ParseError("invalid turn")</c>) and is not shown as position <c>1:1</c>.
/// An empty string source is a real empty input.
/// </summary>
public sealed class ParseError
{
    public ParseError(string message)
        : this(message, offset: 0, source: null)
    {
    }

    private ParseError(
        string message,
        int offset,
        string? source,
        string path = "",
        bool committed = false)
    {
        Message = message;
        Offset = offset;
        Source = source;
        Path = path;
        Committed = committed;
    }

    public string Message { get; }
    public int Offset { get; }
    public string? Source { get; }
    public string Path { get; }
    public bool Committed { get; }

    public int Line => LineCol.Line;
    public int Col => LineCol.Col;
    public string Snippet => Source is { } text ? CurrentLineAt(text, Offset) : "";

    private (int Line, int Col) LineCol =>
        Source is { } text ? Cursor.LineColAt(text, Offset) : (1, 1);

    public ParseError InField(string field)
    {
        var next = Path.Length == 0
            ? field
            : Path.StartsWith('[')
                ? field + Path
                : field + "." + Path;
        return Clone(path: next);
    }

    public ParseError WithMessage(string message) => Clone(message: message);

    public ParseError WithPath(string path) => Clone(path: path);

    /// <summary>Kept for generated parsers; templates are no longer attached to the error text.</summary>
    public ParseError WithTemplate(string template) => this;

    /// <summary>Mark this failure as committed: <c>|</c> / <c>.Opt</c> must not try another branch.</summary>
    public ParseError AsCommitted() => Clone(committed: true);

    /// <summary>Mark this failure as empty: <c>|</c> / <c>.Opt</c> may retry from the same cursor.</summary>
    public ParseError AsEmpty() => Clone(committed: false);

    /// <summary>Attach this error to <paramref name="source"/> at <paramref name="offset"/> if it has no source yet.</summary>
    public ParseError PositionedIfDetached(string source, int offset) =>
        Source is not null
            ? this
            : At(source, offset, Message).WithPath(Path).Clone(committed: Committed);

    public static ParseError At(string source, int offset, string message)
    {
        var at = Math.Clamp(offset, 0, source.Length);
        return new ParseError(message, at, source);
    }

    /// <summary>Keep the error with the largest offset; equal offsets merge “expected …” messages.</summary>
    public static ParseError Merge(ParseError e1, ParseError e2)
    {
        if (e1.Offset > e2.Offset)
            return e1;
        if (e2.Offset > e1.Offset)
            return e2;
        return MergeExpectedAtSameOffset(e1, e2);
    }

    public static ParseError Better(ParseError? current, ParseError next) =>
        current is null ? next : Merge(current, next);

    public override string ToString()
    {
        if (Source is null)
        {
            var where = Path.Length == 0 ? "" : $" ({Path})";
            return $"parse error{where}: {Message}";
        }

        var loc = $"{Line}:{Col}";
        var at = Path.Length == 0 ? loc : $"{loc} ({Path})";
        var head = $"parse error at {at}: {Message}";
        if (Snippet.Length == 0)
            return head;

        var (shown, caretCol) = FitSnippet(Snippet, Col);
        var caret = new string(' ', Math.Max(caretCol - 1, 0)) + "^";
        return $"{head}\n{shown}\n{caret}";
    }

    internal static string CurrentLineAt(string source, int offset)
    {
        if (source.Length == 0)
            return "";
        var at = Math.Clamp(offset, 0, source.Length);
        var lo = at;
        while (lo > 0 && source[lo - 1] != '\n')
            lo--;
        var hi = at;
        while (hi < source.Length && source[hi] != '\n')
            hi++;
        return source[lo..hi];
    }

    /// <summary>Keep long lines readable; return the shown text and a 1-based caret column in that text.</summary>
    internal static (string Shown, int CaretCol) FitSnippet(string line, int col, int max = 80)
    {
        var safeCol = Math.Max(col, 1);
        if (line.Length <= max)
            return (line, Math.Min(safeCol, line.Length + 1));

        var idx = Math.Min(safeCol - 1, line.Length);
        var preferredStart = Math.Max(idx - max / 3, 0);
        var start = Math.Min(preferredStart, Math.Max(line.Length - max, 0));
        var end = Math.Min(start + max, line.Length);
        var prefix = start > 0 ? "…" : "";
        var suffix = end < line.Length ? "…" : "";
        var shown = prefix + line[start..end] + suffix;
        var caretCol = Math.Max(idx - start + prefix.Length + 1, 1);
        return (shown, caretCol);
    }

    private static ParseError PreferredBase(ParseError e1, ParseError e2) =>
        (e1.Source, e2.Source) switch
        {
            (not null, null) => e1,
            (null, not null) => e2,
            _ => e1,
        };

    private static string? ExpectationBody(string message)
    {
        const string oneOf = "expected one of: ";
        const string expected = "expected ";
        if (message.StartsWith(oneOf, StringComparison.Ordinal))
            return message[oneOf.Length..];
        if (message.StartsWith(expected, StringComparison.Ordinal))
            return message[expected.Length..];
        return null;
    }

    private static List<string> SplitExpectationValues(string body)
    {
        var parts = body.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        return [.. parts];
    }

    private static string RenderExpected(List<string> values)
    {
        var distinct = values.Distinct(StringComparer.Ordinal).ToList();
        return distinct.Count switch
        {
            0 => "expected value",
            1 => $"expected {distinct[0]}",
            _ => $"expected one of: {string.Join(" | ", distinct)}",
        };
    }

    private static ParseError ChooseMoreSpecific(ParseError e1, ParseError e2)
    {
        var @base = PreferredBase(e1, e2);
        var b1 = ExpectationBody(e1.Message);
        var b2 = ExpectationBody(e2.Message);
        if (b1 is not null && b2 is null)
            return @base.WithMessage(e2.Message);
        if (b1 is null && b2 is not null)
            return @base.WithMessage(e1.Message);
        return @base;
    }

    private static ParseError MergeExpectedAtSameOffset(ParseError e1, ParseError e2)
    {
        var mergedPath = e1.Path == e2.Path ? e1.Path : "";
        var @base = PreferredBase(e1, e2);
        var left = ExpectationBody(e1.Message);
        var right = ExpectationBody(e2.Message);
        if (left is not null && right is not null)
        {
            var values = SplitExpectationValues(left);
            values.AddRange(SplitExpectationValues(right));
            return @base.WithMessage(RenderExpected(values)).WithPath(mergedPath);
        }

        return ChooseMoreSpecific(e1, e2).WithPath(mergedPath);
    }

    private ParseError Clone(
        string? message = null,
        int? offset = null,
        string? source = null,
        bool sourceSet = false,
        string? path = null,
        bool? committed = null) =>
        new(
            message ?? Message,
            offset ?? Offset,
            sourceSet ? source : Source,
            path ?? Path,
            committed ?? Committed);
}

public sealed class ParseException(ParseError error) : Exception(error.ToString())
{
    public ParseError Error { get; } = error;
}
