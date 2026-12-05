namespace McKeyLib.Parse;

/// <summary>Primitive and structural parsers (entry point, like Kotlin <c>P</c>).</summary>
public static partial class P
{
    public static Parser<int> Int { get; } = s =>
    {
        var t = s.Trim();
        return int.TryParse(t, out var v)
            ? Parsed<int>.Success(v)
            : Parsed<int>.Fail($"'{t}' is not Int");
    };

    public static Parser<long> Long { get; } = s =>
    {
        var t = s.Trim();
        return long.TryParse(t, out var v)
            ? Parsed<long>.Success(v)
            : Parsed<long>.Fail($"'{t}' is not Long");
    };

    public static Parser<double> Double { get; } = s =>
    {
        var t = s.Trim();
        return double.TryParse(t, System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out var v)
            ? Parsed<double>.Success(v)
            : Parsed<double>.Fail($"'{t}' is not Double");
    };

    /// <summary>Preserves the fragment as-is (no trim).</summary>
    public static Parser<string> String { get; } = s => Parsed<string>.Success(s);

    /// <summary>Exactly one character after trim.</summary>
    public static Parser<char> Char { get; } = s =>
    {
        var t = s.Trim();
        if (t.Length == 0)
            return Parsed<char>.Fail("Char on empty string");
        if (t.Length != 1)
            return Parsed<char>.Fail($"'{t}' is not Char");
        return Parsed<char>.Success(t[0]);
    };

    public static Parser<bool> Boolean { get; } = s =>
    {
        var t = s.Trim().ToLowerInvariant();
        return t switch
        {
            "true" or "1" => Parsed<bool>.Success(true),
            "false" or "0" => Parsed<bool>.Success(false),
            _ => Parsed<bool>.Fail($"'{t}' is not Boolean"),
        };
    };
}
