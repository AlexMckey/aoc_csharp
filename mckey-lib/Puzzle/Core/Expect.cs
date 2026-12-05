namespace McKeyLib.Puzzle;

/// <summary>
/// Expected answer for a part: either known or unknown (not checked yet).
/// Default / <see cref="Unknown"/> = do not compare (status stays Verified if solved).
/// </summary>
public readonly struct Expect : IEquatable<Expect>
{
    private readonly bool _known;
    private readonly Answer _value;

    private Expect(bool known, Answer value)
    {
        _known = known;
        _value = value;
    }

    /// <summary>No expected value yet — runner will not fail on mismatch.</summary>
    public static Expect Unknown => default;

    public static Expect Of(Answer answer) => new(true, answer);

    public bool IsKnown => _known;

    public Answer Value =>
        _known ? _value : throw new InvalidOperationException("Expected answer is unknown.");

    public Answer? AsAnswer() => _known ? _value : default;

    public static implicit operator Expect(Answer answer) => Of(answer);
    public static implicit operator Expect(int value) => Of(value);
    public static implicit operator Expect(long value) => Of(value);
    public static implicit operator Expect(uint value) => Of(value);
    public static implicit operator Expect(ulong value) => Of(value);
    public static implicit operator Expect(string value) => Of(value);

    public bool Equals(Expect other) =>
        _known == other._known && (!_known || _value.Equals(other._value));

    public override bool Equals(object? obj) => obj is Expect e && Equals(e);

    public override int GetHashCode() => _known ? _value.GetHashCode() : 0;

    public override string ToString() => _known ? _value.ToString() : "?";

    public static bool operator ==(Expect left, Expect right) => left.Equals(right);
    public static bool operator !=(Expect left, Expect right) => !left.Equals(right);
}
