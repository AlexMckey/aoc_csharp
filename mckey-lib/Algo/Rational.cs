using System.Numerics;

namespace McKeyLib.Algo;

/// <summary>
/// Reduced rational. The denominator is positive; zero is <c>0/1</c>.
/// </summary>
public readonly record struct Rational(BigInteger Numerator, BigInteger Denominator)
{
    public static Rational Zero { get; } = new(BigInteger.Zero, BigInteger.One);

    public static Rational One { get; } = new(BigInteger.One, BigInteger.One);

    public static Rational FromInt(int value) => new(value, BigInteger.One);

    public static Rational Of(BigInteger numerator, BigInteger denominator)
    {
        if (denominator.IsZero)
            throw new ArgumentException("Denominator can't be 0.", nameof(denominator));
        if (numerator.IsZero)
            return Zero;

        var g = BigInteger.GreatestCommonDivisor(BigInteger.Abs(numerator), BigInteger.Abs(denominator));
        var sign = numerator.Sign * denominator.Sign;
        return new(sign * BigInteger.Abs(numerator) / g, BigInteger.Abs(denominator) / g);
    }

    public bool IsZero => Numerator.IsZero;

    /// <summary>Whole number that fits in <see cref="int"/>, otherwise <c>null</c>.</summary>
    public int? AsInt() =>
        Denominator == BigInteger.One && Numerator >= int.MinValue && Numerator <= int.MaxValue
            ? (int)Numerator
            : null;

    public int BitWeight => (int)Numerator.GetBitLength() + (int)Denominator.GetBitLength();

    public static Rational operator +(Rational a, Rational b)
    {
        var g = BigInteger.GreatestCommonDivisor(a.Denominator, b.Denominator);
        var k = a.Denominator / g * b.Denominator;
        var num = a.Numerator * (k / a.Denominator) + b.Numerator * (k / b.Denominator);
        return Of(num, k);
    }

    public static Rational operator -(Rational a, Rational b)
    {
        var g = BigInteger.GreatestCommonDivisor(a.Denominator, b.Denominator);
        var k = a.Denominator / g * b.Denominator;
        var num = a.Numerator * (k / a.Denominator) - b.Numerator * (k / b.Denominator);
        return Of(num, k);
    }

    public static Rational operator *(Rational a, Rational b) =>
        Of(a.Numerator * b.Numerator, a.Denominator * b.Denominator);

    public static Rational operator /(Rational a, Rational b) =>
        Of(a.Numerator * b.Denominator, a.Denominator * b.Numerator);

    public static Rational operator -(Rational a) => new(-a.Numerator, a.Denominator);

    public override string ToString() =>
        Denominator == BigInteger.One ? Numerator.ToString() : $"{Numerator}/{Denominator}";
}
