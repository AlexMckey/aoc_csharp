#nullable enable
namespace McKeyLib.AocParse.Gen;

/// <summary>Compile-time copy of the runtime template grammar (cannot reference net11 runtime).</summary>
internal static class FmtTemplate
{
    internal abstract class Item
    {
        internal sealed class Lit : Item
        {
            internal Lit(string text) => Text = text;
            internal string Text { get; }
        }

        internal sealed class Field : Item
        {
            internal Field(string name, string? spec)
            {
                Name = name;
                Spec = spec;
            }

            internal string Name { get; }
            internal string? Spec { get; }
        }

        internal sealed class SoftWs : Item
        {
            internal static readonly SoftWs Instance = new();
        }
    }

    internal static string? TryParse(
        string fmt0,
        out List<Item> items,
        out List<Item.Field> fields,
        out List<string> used,
        bool margin = false)
    {
        var parsedItems = new List<Item>();
        var parsedFields = new List<Item.Field>();
        var parsedUsed = new List<string>();
        items = parsedItems;
        fields = parsedFields;
        used = parsedUsed;
        try
        {
            var fmt = Normalize(fmt0, margin);
            var i = 0;
            var lit = new System.Text.StringBuilder();

            void FlushLit()
            {
                if (lit.Length > 0)
                {
                    parsedItems.Add(new Item.Lit(lit.ToString()));
                    lit.Clear();
                }
            }

            while (i < fmt.Length)
            {
                var ch = fmt[i];
                if (ch == '~' && i + 1 < fmt.Length && fmt[i + 1] == '~')
                {
                    lit.Append('~');
                    i += 2;
                    continue;
                }

                if (ch == '~')
                {
                    FlushLit();
                    parsedItems.Add(Item.SoftWs.Instance);
                    i++;
                    continue;
                }

                if (ch == '{' && i + 1 < fmt.Length && fmt[i + 1] == '{')
                {
                    lit.Append('{');
                    i += 2;
                    continue;
                }

                if (ch == '}' && i + 1 < fmt.Length && fmt[i + 1] == '}')
                {
                    lit.Append('}');
                    i += 2;
                    continue;
                }

                if (ch == '{')
                {
                    FlushLit();
                    i++;
                    var close = ScanFieldClose(fmt, i, out var scanErr);
                    if (scanErr is not null)
                        return scanErr;
                    var inside = fmt.Substring(i, close - i);
                    i = close + 1;
                    var parsed = ParseFieldInside(inside);
                    if (parsed.Error is { } err)
                        return err;
                    parsedItems.Add(parsed.Field);
                    parsedFields.Add(parsed.Field);
                    parsedUsed.Add(parsed.Field.Name);
                    continue;
                }

                if (ch == '}')
                    return "unmatched '}' in format template (use '}}' for a literal brace)";
                lit.Append(ch);
                i++;
            }

            FlushLit();
            return null;
        }
        catch (Exception e)
        {
            parsedItems.Clear();
            parsedFields.Clear();
            parsedUsed.Clear();
            return e.Message;
        }
    }

    internal static string? TryParseFields(string fmt0, out List<Item.Field> fields, out List<string> used)
    {
        var err = TryParse(fmt0, out _, out fields, out used);
        return err;
    }

    private static int ScanFieldClose(string fmt, int from, out string? error)
    {
        error = null;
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
        {
            error = "unclosed quote in format field";
            return i;
        }

        if (depth != 0)
        {
            error = "unclosed '{...}' in format template";
            return i;
        }

        return i;
    }

    private static (Item.Field Field, string? Error) ParseFieldInside(string inside0)
    {
        if (string.IsNullOrWhiteSpace(inside0))
            return (default!, "empty {} in format template");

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
            var specRaw = inside0.Substring(colon + 1);
            var specErr = ValidateSpec(specRaw);
            if (specErr is not null)
                return (default!, specErr);
            headRaw = inside0.Substring(0, colon);
            specOpt = specRaw;
        }

        var head = headRaw.Trim();
        if (head == "_")
            return (default!, "{_} is not in v1 — drop junk with a Word field or a combinator");
        if (head.EndsWith("?", StringComparison.Ordinal))
            return (default!, "optional fields ({name?}) are not supported; use .Opt() at Layer 3");

        if (head.Length == 0)
            return (default!, "empty field name in {}");
        return (new Item.Field(head, specOpt), null);
    }

    internal static string? ValidateSpec(string raw)
    {
        if (raw.Length == 0)
            return "empty separator after ':' (use :glued, :hws, :line, :blocks, :comma, or a literal)";
        if (raw[0] is '\'' or '"')
        {
            var q = ReadQuoted(raw, raw[0]);
            if (q.Error is not null)
                return q.Error;
            if (q.Value is { Length: 0 })
                return "empty quoted separator (use :glued)";
            return null;
        }

        return raw switch
        {
            "hws" or "line" or "blocks" or "glued" or "comma" => null,
            "ws" or "nl" or "lines" or "blank" =>
                $"'{raw}' is not a separator spec; use :hws, :line, :blocks, :glued, :comma, or a quoted/exact literal",
            _ => null,
        };
    }

    private static (string? Value, string? Error) ReadQuoted(string raw, char q)
    {
        if (raw.Length < 2 || raw[0] != q)
            return (null, $"expected {q}-quoted separator");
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
                        return (null,
                            "\\r separator is unavailable because input newlines are normalized to \\n");
                    case '\\':
                        sb.Append('\\');
                        i += 2;
                        break;
                    case var qesc when qesc == q:
                        sb.Append(qesc);
                        i += 2;
                        break;
                    default:
                        return (null, $"unknown escape '\\{esc}' in quoted separator (use \\n, \\t, \\\\ )");
                }
            }
            else
            {
                sb.Append(c);
                i++;
            }
        }

        if (!closed)
            return (null, $"unclosed {q}-quoted separator");
        if (i != raw.Length)
            return (null, $"trailing junk after separator: '{raw.Substring(i)}'");
        return (sb.ToString(), null);
    }

    internal static bool HasMarginMarker(string raw)
    {
        var lf = raw.Replace("\r\n", "\n").Replace('\r', '\n');
        return lf.Split('\n').Any(l => l.TrimStart().StartsWith("|", StringComparison.Ordinal));
    }

    internal static string Normalize(string raw, bool margin = false)
    {
        var lf = raw.Replace("\r\n", "\n").Replace('\r', '\n');
        var s = margin ? StripMargin(lf) : lf;
        if (s.StartsWith("\n", StringComparison.Ordinal))
            s = s.Substring(1);
        if (s.EndsWith("\n", StringComparison.Ordinal))
            s = s.Substring(0, s.Length - 1);
        return s;
    }

    private static string StripMargin(string s)
    {
        var endsNl = s.EndsWith("\n", StringComparison.Ordinal);
        var lines = s.Split('\n');
        var sb = new System.Text.StringBuilder();
        for (var i = 0; i < lines.Length; i++)
        {
            if (i > 0)
                sb.Append('\n');
            var line = lines[i];
            var trimmed = line.TrimStart();
            sb.Append(trimmed.StartsWith("|", StringComparison.Ordinal) ? trimmed.Substring(1) : line);
        }

        if (endsNl)
            sb.Append('\n');
        return sb.ToString();
    }

    internal static bool IsAllLiteral(List<Item> items) =>
        items.TrueForAll(it => it is not Item.Field);

    internal static string TemplateLead(List<Item> items)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var item in items)
        {
            if (item is Item.Lit lit)
                sb.Append(lit.Text);
            else
                break;
        }

        return sb.ToString();
    }
}
