using System.Text;
using System.Text.RegularExpressions;
using McKeyLib.Parse;

namespace McKeyLib.Parser;

public static partial class P
{
    /// <summary>
    /// Template with <c>{}</c> holes → full-match regex + typed groups.
    /// Example: <c>P.Shape&lt;int,int&gt;("{}|{}")</c> for <c>3|7</c>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>vs <see cref="Match{T1,T2}"/>:</b> you write a readable template instead of a regex with groups.
    /// Literals are regex-escaped; each <c>{}</c> becomes a capture. Optional custom hole:
    /// <c>{pattern}</c> e.g. <c>"{[^|]+}|{.}"</c>.
    /// </para>
    /// <para>
    /// Prefer <see cref="Match{T1,T2}"/> when the pattern is already a regex or needs lookarounds.
    /// Prefer <see cref="Shape{T1,T2}"/> for flat “human” lines with separators.
    /// </para>
    /// </remarks>
    public static Parser<(T1, T2)> Shape<T1, T2>(string template)
        where T1 : notnull
        where T2 : notnull =>
        Match<T1, T2>(TemplateToPattern(template, expectedHoles: 2));

    public static Parser<(T1, T2, T3)> Shape<T1, T2, T3>(string template)
        where T1 : notnull
        where T2 : notnull
        where T3 : notnull =>
        Match<T1, T2, T3>(TemplateToPattern(template, expectedHoles: 3));

    public static Parser<(T1, T2, T3, T4)> Shape<T1, T2, T3, T4>(string template)
        where T1 : notnull
        where T2 : notnull
        where T3 : notnull
        where T4 : notnull =>
        Match<T1, T2, T3, T4>(TemplateToPattern(template, expectedHoles: 4));

    /// <summary>
    /// Reflect: template holes → primary constructor of <typeparamref name="T"/>.
    /// Hole count must match constructor arity.
    /// </summary>
    public static Parser<T> ShapeRec<T>(string template) =>
        RecMatch<T>(TemplateToPattern(template, expectedHoles: null));

    /// <summary>
    /// Convert a shape template to a full-match regex pattern (capture groups for holes).
    /// </summary>
    public static string TemplateToPattern(string template, int? expectedHoles)
    {
        ArgumentNullException.ThrowIfNull(template);
        var sb = new StringBuilder("^");
        var holes = 0;
        var i = 0;
        while (i < template.Length)
        {
            if (template[i] == '{')
            {
                var close = template.IndexOf('}', i + 1);
                if (close < 0)
                    throw new FormatException($"Unclosed '{{' in shape template: {template}");

                var inner = template[(i + 1)..close];
                // {} → default capture; {regex} → custom
                var capture = inner.Length == 0 ? ".+?" : inner;
                sb.Append('(');
                sb.Append(capture);
                sb.Append(')');
                holes++;
                i = close + 1;
            }
            else
            {
                // literal run until next {
                var next = template.IndexOf('{', i);
                if (next < 0) next = template.Length;
                sb.Append(Regex.Escape(template[i..next]));
                i = next;
            }
        }

        sb.Append('$');
        if (expectedHoles is { } n && holes != n)
            throw new FormatException(
                $"Shape template expected {n} hole(s) {{}}, found {holes}: {template}");

        return sb.ToString();
    }
}
