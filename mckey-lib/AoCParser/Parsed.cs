namespace McKeyLib.AocParse;

/// <summary>Result of a <see cref="IParse{T}"/> attempt.</summary>
public abstract record Parsed<T>
{
    public sealed record Ok(T Value) : Parsed<T>;
    public sealed record Err(ParseError Error) : Parsed<T>;

    public static Parsed<T> Success(T value) => new Ok(value);
    public static Parsed<T> Fail(ParseError error) => new Err(error);
    public static Parsed<T> Fail(string message) => new Err(new ParseError(message));

    public bool IsOk => this is Ok;
    public bool IsErr => this is Err;

    public Parsed<TOut> Map<TOut>(Func<T, TOut> f) => this switch
    {
        Ok(var v) => Parsed<TOut>.Success(f(v)),
        Err e => Parsed<TOut>.Fail(e.Error),
        _ => throw new InvalidOperationException(),
    };

    public Parsed<TOut> FlatMap<TOut>(Func<T, Parsed<TOut>> f) => this switch
    {
        Ok(var v) => f(v),
        Err e => Parsed<TOut>.Fail(e.Error),
        _ => throw new InvalidOperationException(),
    };

    public T GetOrThrow() => this switch
    {
        Ok(var v) => v,
        Err e => throw new ParseException(e.Error),
        _ => throw new InvalidOperationException(),
    };

    public T? GetOrNull() => this is Ok ok ? ok.Value : default;

    public ParseError? ErrorOrNull() => this is Err e ? e.Error : null;
}

internal static class Parsed
{
    public static Parsed<IReadOnlyList<T>> Sequence<T>(IEnumerable<Parsed<T>> items)
    {
        var acc = new List<T>();
        foreach (var item in items)
        {
            switch (item)
            {
                case Parsed<T>.Ok ok:
                    acc.Add(ok.Value);
                    break;
                case Parsed<T>.Err err:
                    return Parsed<IReadOnlyList<T>>.Fail(err.Error);
            }
        }

        return Parsed<IReadOnlyList<T>>.Success(acc);
    }

    public static Parsed<List<T>> SequenceList<T>(IEnumerable<Parsed<T>> items)
    {
        var acc = new List<T>();
        foreach (var item in items)
        {
            switch (item)
            {
                case Parsed<T>.Ok ok:
                    acc.Add(ok.Value);
                    break;
                case Parsed<T>.Err err:
                    return Parsed<List<T>>.Fail(err.Error);
            }
        }

        return Parsed<List<T>>.Success(acc);
    }
}
