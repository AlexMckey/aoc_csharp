using System.Reflection;

namespace McKeyLib.AocParse;

/// <summary>
/// Unit enums: <see cref="LitAttribute"/> is an exact prefix (declaration order).
/// Otherwise a case-insensitive match of the member name — not a first-letter shortcut.
/// </summary>
internal static class EnumParse
{
    public static IParse<object> Of(Type enumType)
    {
        if (!enumType.IsEnum)
            throw new InvalidOperationException($"AoCParser.Of: {enumType.Name} is not an enum");

        var litTokens = new List<(string Token, object Value)>();
        var nameTokens = new List<(string Token, object Value)>();
        foreach (var raw in System.Enum.GetValues(enumType))
        {
            var name = System.Enum.GetName(enumType, raw!)!;
            var field = enumType.GetField(name, BindingFlags.Public | BindingFlags.Static);
            var lit = field?.GetCustomAttribute<LitAttribute>()?.Value;
            if (lit is not null)
            {
                if (lit.Length == 0)
                    throw new InvalidOperationException($"[Lit] on {enumType.Name}.{name} must not be empty");
                litTokens.Add((lit, raw!));
            }
            else
            {
                nameTokens.Add((name, raw!));
            }
        }

        var allTokens = litTokens.Concat(nameTokens).ToList();
        var dup = allTokens.GroupBy(t => t.Token, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToList();
        if (dup.Count > 0)
            throw new InvalidOperationException($"AoCParser.Of({enumType.Name}): duplicate enum tokens: {string.Join(", ", dup)}");

        var label = enumType.Name;
        var expected = string.Join('|', allTokens.Select(t => t.Token));

        return new FuncParse<object>(
            c =>
            {
                var r = c.Rest;
                if (r.Length == 0)
                    return Parsed<object>.Fail(c.Error($"expected {label} ({expected})"));

                foreach (var (tok, value) in litTokens)
                {
                    if (r.StartsWith(tok, StringComparison.Ordinal))
                    {
                        c.Advance(tok.Length);
                        return Parsed<object>.Success(value);
                    }
                }

                var mark = c.AbsolutePos;
                switch (c.TakeWordHere())
                {
                    case Parsed<string>.Ok ok:
                        foreach (var (tok, value) in nameTokens)
                        {
                            if (ok.Value.Equals(tok, StringComparison.OrdinalIgnoreCase))
                                return Parsed<object>.Success(value);
                        }

                        c.Restore(mark);
                        return Parsed<object>.Fail(c.Error(
                            $"expected {label} ({expected}), got {Cursor.Preview(ok.Value, 8)}"));
                    case Parsed<string>.Err e:
                        c.Restore(mark);
                        return Parsed<object>.Fail(e.Error);
                    default:
                        throw new InvalidOperationException();
                }
            });
    }

    public static IParse<T> Of<T>() where T : struct, System.Enum =>
        Of(typeof(T)).Map(o => (T)o);
}
