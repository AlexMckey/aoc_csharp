using System.Text.RegularExpressions;

namespace McKeyLib.Parse;

/// <summary>Layer A+: ergonomic <see cref="string"/> helpers for AoC input.</summary>
public static class StringParsers
{
    private static readonly Regex Nums = new(@"-?\d+", RegexOptions.Compiled);

    public static IReadOnlyList<int> AllInts(this string s) =>
        Nums.Matches(s).Select(m => int.Parse(m.Value)).ToList();

    public static IReadOnlyList<long> AllLongs(this string s) =>
        Nums.Matches(s).Select(m => long.Parse(m.Value)).ToList();

    public static IReadOnlyList<(int A, int B)> IntPairs(this string s) =>
        s.AllInts().Chunk(2).Where(c => c.Length == 2).Select(c => (c[0], c[1])).ToList();

    /// <summary>Physical lines; normalizes CRLF/CR to LF. Keeps empty lines.</summary>
    public static IReadOnlyList<string> Lines(this string s) =>
        s.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');

    public static IReadOnlyList<string> NonEmptyLines(this string s) =>
        s.Lines().Where(l => l.Length > 0).ToList();

    /// <summary>Non-empty blank-line-separated blocks (raw strings).</summary>
    public static IReadOnlyList<string> Blocks(this string s) =>
        Regex.Split(s.Replace("\r\n", "\n").Replace('\r', '\n'), @"(?:\n){2}")
            .Where(b => b.Length > 0)
            .ToList();

    public static IReadOnlyList<int> SplitInts(this string s, string sep = "\n") =>
        s.Split(sep).Select(int.Parse).ToList();

    public static IReadOnlyList<long> SplitLongs(this string s, string sep = "\n") =>
        s.Split(sep).Select(long.Parse).ToList();

    public static (string A, string B) SplitPair(this string s, string pairSep = " ")
    {
        var parts = s.Split(pairSep, 2, StringSplitOptions.None);
        if (parts.Length < 2)
            throw new FormatException($"Expected pair separated by '{pairSep}'");
        return (parts[0], parts[1]);
    }

    public static (int A, int B) SplitIntPair(this string s, string pairSep = " ")
    {
        var (a, b) = s.SplitPair(pairSep);
        return (int.Parse(a.Trim()), int.Parse(b.Trim()));
    }

    public static IReadOnlyList<T> MatchesMap<T>(this string s, Regex regex, Func<Match, T> map) =>
        regex.Matches(s).Select(map).ToList();

    public static IReadOnlyList<T> MatchesMap<T>(this string s, string pattern, Func<Match, T> map) =>
        s.MatchesMap(new Regex(pattern, RegexOptions.Compiled), map);

    /// <summary>Parse with <paramref name="parser"/>, throw <see cref="ParseException"/> on failure.</summary>
    public static T Parse<T>(this string s, Parser<T> parser) => parser(s).GetOrThrow();

    /// <summary>Parse with <paramref name="parser"/> without throwing.</summary>
    public static Parsed<T> TryParse<T>(this string s, Parser<T> parser) => parser(s);
}
