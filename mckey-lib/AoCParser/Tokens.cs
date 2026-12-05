namespace McKeyLib.AocParse;

/// <summary>Non-whitespace token (<c>\S+</c>).</summary>
public readonly record struct Word(string Value)
{
    public override string ToString() => Value;
    public static implicit operator string(Word w) => w.Value;
}

/// <summary>One physical line, including interior spaces. The terminator is consumed, not kept.</summary>
public readonly record struct Line(string Value)
{
    public override string ToString() => Value;
    public static implicit operator string(Line l) => l.Value;
}

/// <summary>Entire remaining fragment (does not trim).</summary>
public readonly record struct Rest(string Value)
{
    public override string ToString() => Value;
    public static implicit operator string(Rest r) => r.Value;
}

/// <summary>Digit characters → list of 0–9.</summary>
public readonly record struct Digits(IReadOnlyList<int> Value)
{
    public List<int> ToList() => Value.ToList();
    public override string ToString() => string.Concat(Value.Select(d => (char)('0' + d)));
}

/// <summary><c>#</c>/<c>.</c> (and <c>1</c>/<c>0</c>) → booleans (<c>true</c> = <c>#</c>/<c>1</c>).</summary>
public readonly record struct Bits(IReadOnlyList<bool> Value)
{
    public List<bool> ToList() => Value.ToList();

    public override string ToString() =>
        string.Concat(Value.Select(b => b ? '#' : '.'));
}

/// <summary><c>List&lt;T&gt;</c> split on newlines (same as <c>:line</c>). Use when the Layer-1 ladder would pick the wrong break.</summary>
public readonly record struct Lines<T>(List<T> Value)
{
    public List<T> ToList() => Value;
    public static implicit operator List<T>(Lines<T> x) => x.Value;
}

/// <summary><c>List&lt;T&gt;</c> split on blank lines (same as <c>:blocks</c>).</summary>
public readonly record struct Blocks<T>(List<T> Value)
{
    public List<T> ToList() => Value;
    public static implicit operator List<T>(Blocks<T> x) => x.Value;
}

/// <summary><c>List&lt;T&gt;</c> split on <c>,</c> (strict, no Layer-1 pad). Custom specs: <see cref="AoCParserExtensions.SepBy{T}(IParse{T}, string)"/>.</summary>
public readonly record struct Sep<T>(List<T> Value)
{
    public List<T> ToList() => Value;
    public static implicit operator List<T>(Sep<T> x) => x.Value;
}
