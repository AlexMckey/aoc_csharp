namespace McKeyLib.Parse;

/// <summary>Parses a whole string fragment into <typeparamref name="T"/>.</summary>
public delegate Parsed<T> Parser<T>(string fragment);

public static class ParserOps
{
    public static Parser<TOut> Map<T, TOut>(this Parser<T> p, Func<T, TOut> f) =>
        s => p(s).Map(f);

    public static Parser<TOut> FlatMap<T, TOut>(this Parser<T> p, Func<T, Parsed<TOut>> f) =>
        s => p(s).FlatMap(f);

    public static Parser<T> Trimmed<T>(this Parser<T> p) =>
        s => p(s.Trim());

    public static Parser<T> Or<T>(this Parser<T> p, Parser<T> other) => s =>
    {
        var r = p(s);
        return r is Parsed<T>.Ok ? r : other(s);
    };

    /// <summary>Applies field parsers to tokens in order; rejects extras; path = field label.</summary>
    public static Parsed<IReadOnlyList<object?>> ApplyParsers(
        IReadOnlyList<string> tokens,
        IReadOnlyList<Parser<object?>> parsers,
        IReadOnlyList<string> labels,
        Func<int, string?>? context = null)
    {
        var acc = new List<object?>(parsers.Count);
        var ti = 0;
        var pi = 0;
        while (pi < parsers.Count)
        {
            if (ti >= tokens.Count)
            {
                var label = pi < labels.Count ? labels[pi] : "_";
                return Parsed<IReadOnlyList<object?>>.Fail($"Missing field '{label}'", label);
            }

            var labelNow = pi < labels.Count ? labels[pi] : "_";
            var idx = ti;
            switch (parsers[pi](tokens[ti]))
            {
                case Parsed<object?>.Ok ok:
                    acc.Add(ok.Value);
                    ti++;
                    pi++;
                    break;
                case Parsed<object?>.Err err:
                {
                    var e = err.Error.Prepend(labelNow);
                    var ctx = context?.Invoke(idx);
                    if (ctx is not null)
                        e = e.Prepend(ctx);
                    return Parsed<IReadOnlyList<object?>>.Fail(e);
                }
            }
        }

        if (ti < tokens.Count)
        {
            var extra = string.Join(", ", tokens.Skip(ti));
            return Parsed<IReadOnlyList<object?>>.Fail($"Extra tokens: [{extra}]");
        }

        return Parsed<IReadOnlyList<object?>>.Success(acc);
    }

    public static Parsed<IReadOnlyList<T>> TraverseIndexed<T>(
        IReadOnlyList<(string Fragment, int Index)> items,
        Func<int, string> context,
        Parser<T> p)
    {
        var acc = new List<T>(items.Count);
        foreach (var (fragment, index) in items)
        {
            switch (p(fragment))
            {
                case Parsed<T>.Ok ok:
                    acc.Add(ok.Value);
                    break;
                case Parsed<T>.Err err:
                    return Parsed<IReadOnlyList<T>>.Fail(err.Error.Prepend(context(index)));
            }
        }

        return Parsed<IReadOnlyList<T>>.Success(acc);
    }

    /// <summary>Box a typed parser as <see cref="Parser{T}"/> of <c>object?</c> for product application.</summary>
    public static Parser<object?> Box<T>(this Parser<T> p) => s => p(s).Map(v => (object?)v);
}
