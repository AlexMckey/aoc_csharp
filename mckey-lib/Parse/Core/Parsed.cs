namespace McKeyLib.Parse;

/// <summary>Result of parsing a string fragment.</summary>
public abstract record Parsed<T>
{
    public sealed record Ok(T Value) : Parsed<T>;
    public sealed record Err(ParserError Error) : Parsed<T>;

    public static Parsed<T> Success(T value) => new Ok(value);
    public static Parsed<T> Fail(string message, string path = "") => new Err(new ParserError(message, path));
    public static Parsed<T> Fail(ParserError error) => new Err(error);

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

    public bool IsOk => this is Ok;
    public bool IsErr => this is Err;
}

public sealed class ParseException(ParserError error) : Exception(error.ToString())
{
    public ParserError Error { get; } = error;
}
