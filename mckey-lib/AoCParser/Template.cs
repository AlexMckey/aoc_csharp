namespace McKeyLib.AocParse;

/// <summary>One item of a compiled format template.</summary>
public abstract record TItem
{
    public sealed record Lit(string Text) : TItem;
    public sealed record Field(string Name, string? Spec) : TItem;
    public sealed record SoftWs : TItem;
}

/// <summary>
/// Layer-2 format grammar (aligned with Scala):
/// <code>
/// template ::= (literal | field | '~')*
/// field    ::= '{' name (':' spec)? '}'
/// spec     ::= hws | line | blocks | glued | comma | quoted | exact
/// </code>
/// <c>~</c> is optional horizontal whitespace; <c>~~</c> is a literal tilde.
/// </summary>
public static class Template
{
    public static string Normalize(string raw, bool margin = false)
    {
        var lf = raw.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        var s = margin ? StripMargin(lf) : lf;
        if (s.StartsWith('\n'))
            s = s[1..];
        if (s.EndsWith('\n'))
            s = s[..^1];
        return s;
    }

    public static bool HasMarginMarker(string raw)
    {
        var lf = raw.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        return lf.Split('\n').Any(l => l.TrimStart().StartsWith('|'));
    }

    public static IReadOnlyList<TItem> Parse(string fmt0, bool margin = false)
    {
        var fmt = Normalize(fmt0, margin);
        var outItems = new List<TItem>();
        var lit = new System.Text.StringBuilder();
        var i = 0;

        void FlushLit()
        {
            if (lit.Length > 0)
            {
                outItems.Add(new TItem.Lit(lit.ToString()));
                lit.Clear();
            }
        }

        while (i < fmt.Length)
        {
            var ch = fmt[i];
            switch (ch)
            {
                case '~' when i + 1 < fmt.Length && fmt[i + 1] == '~':
                    lit.Append('~');
                    i += 2;
                    break;
                case '~':
                    FlushLit();
                    outItems.Add(new TItem.SoftWs());
                    i++;
                    break;
                case '{' when i + 1 < fmt.Length && fmt[i + 1] == '{':
                    lit.Append('{');
                    i += 2;
                    break;
                case '}' when i + 1 < fmt.Length && fmt[i + 1] == '}':
                    lit.Append('}');
                    i += 2;
                    break;
                case '{':
                {
                    FlushLit();
                    i++;
                    var close = ScanFieldClose(fmt, i);
                    var inside = fmt[i..close];
                    i = close + 1;
                    outItems.Add(ParseFieldInside(inside));
                    break;
                }
                case '}':
                    throw new TemplateException("unmatched '}' in format template (use '}}' for a literal brace)");
                default:
                    lit.Append(ch);
                    i++;
                    break;
            }
        }

        FlushLit();
        return outItems;
    }

    /// <summary>
    /// Index of the <c>}</c> that closes a <c>{...}</c> field starting at <paramref name="from"/>.
    /// Quotes and backslash escapes inside the field are respected so a spec
    /// like <c>'}'</c> is not treated as the closer.
    /// </summary>
    internal static int ScanFieldClose(string fmt, int from)
    {
        var i = from;
        var depth = 1;
        var quote = '\0';
        var escaped = false;
        while (i < fmt.Length && depth > 0)
        {
            var ch = fmt[i];
            if (quote != '\0')
            {
                if (escaped)
                {
                    escaped = false;
                    i++;
                }
                else if (ch == '\\')
                {
                    escaped = true;
                    i++;
                }
                else if (ch == quote)
                {
                    quote = '\0';
                    i++;
                }
                else
                {
                    i++;
                }
            }
            else
            {
                switch (ch)
                {
                    case '\'' or '"':
                        quote = ch;
                        i++;
                        break;
                    case '{':
                        depth++;
                        i++;
                        break;
                    case '}':
                        depth--;
                        if (depth > 0)
                            i++;
                        break;
                    default:
                        i++;
                        break;
                }
            }
        }

        if (quote != '\0')
            throw new TemplateException("unclosed quote in format field");
        if (depth != 0)
            throw new TemplateException("unclosed '{...}' in format template");
        return i;
    }

    /// <summary>
    /// Do not trim the whole inside — trailing spaces after <c>:</c> are
    /// significant (<c>{win: }</c> → exact single-space separator).
    /// </summary>
    internal static TItem.Field ParseFieldInside(string inside0)
    {
        if (inside0.Trim().Length == 0)
            throw new TemplateException("empty {} in format template");

        var colon = inside0.IndexOf(':');
        string headRaw;
        string? specOpt;
        if (colon < 0)
        {
            headRaw = inside0;
            specOpt = null;
        }
        else
        {
            var specRaw = inside0[(colon + 1)..];
            if (!Sep.TryParseSpec(specRaw, out _, out var err))
                throw new TemplateException(err);
            headRaw = inside0[..colon];
            specOpt = specRaw;
        }

        var head = headRaw.Trim();
        if (head == "_")
            throw new TemplateException("{_} is not in v1 — drop junk with a Word field or a combinator");
        if (head.EndsWith('?'))
            throw new TemplateException("optional fields ({name?}) are not supported; use .Opt() at Layer 3");

        if (head.Length == 0)
            throw new TemplateException("empty field name in {}");
        return new TItem.Field(head, specOpt);
    }

    private static string StripMargin(string s)
    {
        var endsNl = s.EndsWith('\n');
        var lines = s.Split('\n');
        var sb = new System.Text.StringBuilder();
        for (var i = 0; i < lines.Length; i++)
        {
            if (i > 0)
                sb.Append('\n');
            var line = lines[i];
            var trimmed = line.TrimStart();
            sb.Append(trimmed.StartsWith('|') ? trimmed[1..] : line);
        }

        if (endsNl)
            sb.Append('\n');
        return sb.ToString();
    }
}

public sealed class TemplateException(string message) : Exception(message);
