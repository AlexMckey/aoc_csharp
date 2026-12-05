using System.Collections.Concurrent;
using System.Reflection;
using System.Text.RegularExpressions;

namespace McKeyLib.Parse;

/// <summary>
/// Layer C: reflection sugar — build a type from primary constructor parameters.
/// Supported parameter types: int, long, double, float, string, char, bool (and nullable).
/// </summary>
public static partial class P
{
    private static readonly ConcurrentDictionary<Type, ConstructorInfo> CtorCache = new();

    /// <summary>Split by <paramref name="delim"/> (regex) and build <typeparamref name="T"/>.</summary>
    public static Parser<T> SplitTo<T>(string delim) => s =>
    {
        var tokens = Regex.Split(s, delim);
        return ParseTokens<T>(tokens);
    };

    /// <summary>Full-match <paramref name="regex"/>; capture groups → constructor parameters.</summary>
    public static Parser<T> MatchTo<T>(Regex regex) => s =>
    {
        var m = regex.Match(s);
        if (!m.Success || m.Length != s.Length)
            return Parsed<T>.Fail("Regex did not match entire input");

        var groups = new List<string>(m.Groups.Count - 1);
        for (var i = 1; i < m.Groups.Count; i++)
            groups.Add(m.Groups[i].Value);
        return ParseTokens<T>(groups);
    };

    public static Parser<T> MatchTo<T>(string pattern) =>
        MatchTo<T>(new Regex(pattern, RegexOptions.Compiled));

    private static Parsed<T> ParseTokens<T>(IReadOnlyList<string> tokens)
    {
        var type = typeof(T);
        if (!CtorCache.TryGetValue(type, out var ctor))
        {
            ctor = type.GetConstructors(BindingFlags.Public | BindingFlags.Instance)
                .OrderByDescending(c => c.GetParameters().Length)
                .FirstOrDefault();
            if (ctor is null)
                return Parsed<T>.Fail($"No public constructor for {type.Name}");
            CtorCache[type] = ctor;
        }

        var parameters = ctor.GetParameters();
        var labels = parameters.Select(p => p.Name ?? "_").ToList();
        var parsers = parameters.Select(p => ParserFor(p.ParameterType)).ToList();

        var applied = ParserOps.ApplyParsers(tokens, parsers, labels);
        return applied.FlatMap(values =>
        {
            try
            {
                var obj = ctor.Invoke(values.ToArray());
                return Parsed<T>.Success((T)obj!);
            }
            catch (Exception ex)
            {
                return Parsed<T>.Fail($"Failed to construct {type.Name}: {ex.InnerException?.Message ?? ex.Message}");
            }
        });
    }

    private static Parser<object?> ParserFor(Type type)
    {
        var underlying = Nullable.GetUnderlyingType(type);
        var isNullable = underlying is not null || !type.IsValueType;
        var target = underlying ?? type;

        var baseParser = ParserForNonNull(target);
        if (!isNullable)
            return baseParser;

        return s =>
        {
            if (s.Length == 0)
                return Parsed<object?>.Success(null);
            return baseParser(s);
        };
    }

    private static Parser<object?> ParserForNonNull(Type type)
    {
        if (type == typeof(int))
            return Int.Box();
        if (type == typeof(long))
            return Long.Box();
        if (type == typeof(double))
            return Double.Box();
        if (type == typeof(float))
            return s =>
            {
                var t = s.Trim();
                return float.TryParse(t, System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out var v)
                    ? Parsed<object?>.Success(v)
                    : Parsed<object?>.Fail($"'{t}' is not Float");
            };
        if (type == typeof(string))
            return String.Box();
        if (type == typeof(char))
            return Char.Box();
        if (type == typeof(bool))
            return Boolean.Box();

        throw new NotSupportedException(
            $"Reflect layer supports only scalar fields; unsupported type: {type.Name}");
    }
}
