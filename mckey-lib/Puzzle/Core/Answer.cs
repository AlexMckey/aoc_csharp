namespace McKeyLib.Puzzle;

/// <summary>
/// Canonical puzzle answer (string form for comparison and display).
/// Implicit conversions from numbers and strings:
/// <c>return 42;</c>, <c>return "AB12";</c>, <c>return null;</c> for unsolved.
/// </summary>
public readonly record struct Answer(string Value)
{
    public Answer(int value) : this(value.ToString()) { }
    public Answer(long value) : this(value.ToString()) { }
    public Answer(uint value) : this(value.ToString()) { }
    public Answer(ulong value) : this(value.ToString()) { }

    public static implicit operator Answer(int value) => new(value);
    public static implicit operator Answer(long value) => new(value);
    public static implicit operator Answer(uint value) => new(value);
    public static implicit operator Answer(ulong value) => new(value);
    public static implicit operator Answer(string value) => new(value);

    public override string ToString() => Value;
}
