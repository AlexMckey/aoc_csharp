using System.Collections.Concurrent;
using System.Globalization;
using McKeyLib.Geometry;
using McKeyLib.Parse;

namespace McKeyLib.Parser;

/// <summary>
/// Type-first parse façade over <see cref="McKeyLib.Parse"/>.
/// Prefer <c>using McKeyLib.Parser</c> alone (do not mix with <c>McKeyLib.Parse.P</c> — both use <c>P</c>).
/// </summary>
public static partial class P
{
    private static readonly ConcurrentDictionary<Type, Delegate> Custom = new();

    static P()
    {
        // Built-in non-IParsable / domain types
        Register(PosParser);
    }

    /// <summary>Register a custom atom parser for <typeparamref name="T"/> (e.g. domain types).</summary>
    public static void Register<T>(Parser<T> parser) where T : notnull
    {
        ArgumentNullException.ThrowIfNull(parser);
        Custom[typeof(T)] = parser;
    }

    /// <summary>Atom parser for <typeparamref name="T"/> (registry → special cases → <see cref="IParsable{T}"/>).</summary>
    public static Parser<T> Of<T>() where T : notnull
    {
        if (Custom.TryGetValue(typeof(T), out var d))
            return (Parser<T>)d;

        if (typeof(T) == typeof(string))
            return (Parser<T>)(object)StringParser;

        if (typeof(T) == typeof(char))
            return (Parser<T>)(object)CharParser;

        // IParsable<T> for int, long, double, bool, …
        return ParsableAtom<T>();
    }

    // --- expressive scalar synonyms (same instances as Of where possible) ---

    public static Parser<int> Int => Of<int>();
    public static Parser<long> Long => Of<long>();
    public static Parser<double> Double => Of<double>();
    public static Parser<float> Float => Of<float>();
    public static Parser<bool> Bool => Of<bool>();
    public static Parser<string> String => Of<string>();
    public static Parser<char> Char => Of<char>();
    public static Parser<Geometry.Pos> Pos => Of<Geometry.Pos>();

    private static Parser<string> StringParser { get; } =
        s => Parsed<string>.Success(s);

    private static Parser<char> CharParser { get; } = s =>
    {
        var t = s.Trim();
        if (t.Length == 0)
            return Parsed<char>.Fail("Char on empty string");
        if (t.Length != 1)
            return Parsed<char>.Fail($"'{t}' is not Char");
        return Parsed<char>.Success(t[0]);
    };

    private static Parser<Geometry.Pos> PosParser { get; } = s =>
        Geometry.Pos.TryParse(s, out var p)
            ? Parsed<Geometry.Pos>.Success(p)
            : Parsed<Geometry.Pos>.Fail($"'{s.Trim()}' is not Pos");

    private static Parser<T> ParsableAtom<T>() where T : notnull =>
        ParsableCache<T>.Parser;

    private static class ParsableCache<T> where T : notnull
    {
        public static Parser<T> Parser { get; } = Create();

        private static Parser<T> Create()
        {
            // IParsable check without invalid open generic constraint on T
            var isParsable = typeof(T).GetInterfaces().Any(i =>
                i.IsGenericType
                && i.GetGenericTypeDefinition() == typeof(IParsable<>)
                && i.GenericTypeArguments[0] == typeof(T));

            if (!isParsable)
            {
                throw new NotSupportedException(
                    $"No parser for {typeof(T).Name}. Use P.Register<T>(...) or implement IParsable<{typeof(T).Name}>.");
            }

            return s =>
            {
                var t = s.Trim();
                if (t.Length == 0 && typeof(T) != typeof(string))
                    return Parsed<T>.Fail($"empty is not {typeof(T).Name}");

                if (ParsableInvoke.TryParse<T>(t, out var value))
                    return Parsed<T>.Success(value!);
                return Parsed<T>.Fail($"'{t}' is not {typeof(T).Name}");
            };
        }
    }
}

file static class ParsableInvoke
{
    public static bool TryParse<T>(string s, out T? value) where T : notnull
    {
        // Pattern: call T.TryParse via IParsable when T : IParsable<T>
        if (typeof(T).GetInterfaces().Any(i =>
                i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IParsable<>)
                                && i.GenericTypeArguments[0] == typeof(T)))
        {
            // Use non-generic path through Known for common types first (fast path)
            if (typeof(T) == typeof(int))
            {
                var ok = int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v);
                value = ok ? (T)(object)v : default;
                return ok;
            }

            if (typeof(T) == typeof(long))
            {
                var ok = long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v);
                value = ok ? (T)(object)v : default;
                return ok;
            }

            if (typeof(T) == typeof(double))
            {
                var ok = double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v);
                value = ok ? (T)(object)v : default;
                return ok;
            }

            if (typeof(T) == typeof(float))
            {
                var ok = float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v);
                value = ok ? (T)(object)v : default;
                return ok;
            }

            if (typeof(T) == typeof(bool))
            {
                var t = s.Trim().ToLowerInvariant();
                switch (t)
                {
                    case "true" or "1":
                        value = (T)(object)true;
                        return true;
                    case "false" or "0":
                        value = (T)(object)false;
                        return true;
                    default:
                        value = default;
                        return false;
                }
            }

            // Generic IParsable via reflection (enums, BigInteger, custom)
            var method = typeof(T).GetMethod(
                "TryParse",
                [typeof(string), typeof(IFormatProvider), typeof(T).MakeByRefType()]);
            if (method is not null)
            {
                var args = new object?[] { s, CultureInfo.InvariantCulture, null };
                var ok = (bool)method.Invoke(null, args)!;
                value = ok ? (T)args[2]! : default;
                return ok;
            }

            // Some types: TryParse(string, out T) only
            method = typeof(T).GetMethod("TryParse", [typeof(string), typeof(T).MakeByRefType()]);
            if (method is not null)
            {
                var args = new object?[] { s, null };
                var ok = (bool)method.Invoke(null, args)!;
                value = ok ? (T)args[1]! : default;
                return ok;
            }
        }

        value = default;
        return false;
    }
}
