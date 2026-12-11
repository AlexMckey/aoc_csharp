namespace McKeyLib.Intervals;

/// <summary>
/// Integer interval. Bounds may be open or closed. <see cref="Empty"/> contains no points.
/// </summary>
public readonly struct Interval : IEquatable<Interval>
{
    private readonly Bound _low;
    private readonly Bound _high;
    private readonly bool _present;

    private Interval(Bound low, Bound high)
    {
        _low = low;
        _high = high;
        _present = true;
    }

    public static Interval Empty => default;

    public bool IsEmpty => !_present;

    public static Interval Point(long value) => Closed(value, value);

    public static Interval Closed(long low, long high) =>
        low <= high ? new Interval(new Bound(low, true), new Bound(high, true)) : Empty;

    public long Length
    {
        get
        {
            if (IsEmpty)
                return 0;
            var modifier = (_low.Closed, _high.Closed) switch
            {
                (false, false) => -1L,
                (true, true) => 1L,
                _ => 0L,
            };
            return checked(_high.Value - _low.Value + modifier);
        }
    }

    public Interval Shift(long delta)
    {
        if (IsEmpty || delta == 0)
            return this;
        return FromBounds(
            new Bound(checked(_low.Value + delta), _low.Closed),
            new Bound(checked(_high.Value + delta), _high.Closed));
    }

    /// <summary>Maps each bound <c>p</c> to <c>origin - p</c>. The open/closed kind stays with the value.</summary>
    public Interval Reflect(long origin)
    {
        if (IsEmpty)
            return this;
        return FromBounds(
            new Bound(checked(origin - _high.Value), _high.Closed),
            new Bound(checked(origin - _low.Value), _low.Closed));
    }

    /// <summary>Points strictly less than <paramref name="point"/>.</summary>
    public Interval Below(long point) => SplitBefore(point).Left;

    /// <summary>Points less than or equal to <paramref name="point"/>.</summary>
    public Interval AtMost(long point) => SplitAfter(point).Left;

    /// <summary>Points greater than or equal to <paramref name="point"/>.</summary>
    public Interval AtLeast(long point) => SplitBefore(point).Right;

    /// <summary>Points strictly greater than <paramref name="point"/>.</summary>
    public Interval Above(long point) => SplitAfter(point).Right;

    public bool Equals(Interval other) =>
        IsEmpty ? other.IsEmpty : !other.IsEmpty && _low == other._low && _high == other._high;

    public override bool Equals(object? obj) => obj is Interval other && Equals(other);

    public override int GetHashCode() => IsEmpty ? 0 : HashCode.Combine(_low, _high);

    public override string ToString() =>
        IsEmpty ? "[]" : $"{(_low.Closed ? "[" : "(")}{_low.Value}, {_high.Value}{(_high.Closed ? "]" : ")")}";

    public static bool operator ==(Interval left, Interval right) => left.Equals(right);

    public static bool operator !=(Interval left, Interval right) => !left.Equals(right);

    internal bool TryMerge(Interval that, out Interval merged)
    {
        if (!Intersects(that) && !AdjacentTo(that))
        {
            merged = default;
            return false;
        }

        merged = FromBounds(LowerHull(_low, that._low), UpperHull(_high, that._high));
        return true;
    }

    internal static int CompareStart(Interval a, Interval b)
    {
        var byValue = a._low.Value.CompareTo(b._low.Value);
        if (byValue != 0)
            return byValue;
        if (a._low.Closed == b._low.Closed)
            return 0;
        return a._low.Closed ? -1 : 1;
    }

    private (Interval Left, Interval Right) SplitBefore(long point) => SplitAt(point, pointOnLeft: false);

    private (Interval Left, Interval Right) SplitAfter(long point) => SplitAt(point, pointOnLeft: true);

    private (Interval Left, Interval Right) SplitAt(long point, bool pointOnLeft)
    {
        if (IsEmpty)
            return (Empty, Empty);

        var leftCut = new Bound(point, pointOnLeft);
        var rightCut = new Bound(point, !pointOnLeft);
        var left = Ground(FromBounds(_low, TighterHigh(_high, leftCut)));
        var right = Ground(FromBounds(TighterLow(_low, rightCut), _high));
        return (left, right);
    }

    private bool Intersects(Interval that)
    {
        var maxLow = TighterLow(_low, that._low);
        var minHigh = TighterHigh(_high, that._high);
        if (maxLow.Value < minHigh.Value)
            return true;
        return maxLow.Value == minHigh.Value && maxLow.Closed && minHigh.Closed;
    }

    private bool AdjacentTo(Interval that)
    {
        var touchRight = _high.Value == that._low.Value && (_high.Closed || that._low.Closed);
        var touchLeft = that._high.Value == _low.Value && (that._high.Closed || _low.Closed);
        var stepRight = _high.Value != long.MaxValue
                        && _high.Value + 1 == that._low.Value
                        && _high.Closed
                        && that._low.Closed;
        var stepLeft = that._high.Value != long.MaxValue
                       && that._high.Value + 1 == _low.Value
                       && that._high.Closed
                       && _low.Closed;
        return touchRight || touchLeft || stepRight || stepLeft;
    }

    private static Interval FromBounds(Bound low, Bound high)
    {
        if (low.Value < high.Value)
            return new Interval(low, high);
        if (low.Value == high.Value && low.Closed && high.Closed)
            return new Interval(low, high);
        return Empty;
    }

    private static Interval Ground(Interval interval) =>
        interval.IsEmpty || interval.HasPoint() ? interval : Empty;

    private bool HasPoint()
    {
        var start = _low.Closed ? _low.Value : checked(_low.Value + 1);
        var end = _high.Closed ? _high.Value : checked(_high.Value - 1);
        return start <= end;
    }

    /// <summary>Farther-right lower bound. Equal values keep an open end when either side is open.</summary>
    private static Bound TighterLow(Bound a, Bound b)
    {
        if (a.Value != b.Value)
            return a.Value > b.Value ? a : b;
        return new Bound(a.Value, a.Closed && b.Closed);
    }

    /// <summary>Farther-left upper bound. Equal values keep an open end when either side is open.</summary>
    private static Bound TighterHigh(Bound a, Bound b)
    {
        if (a.Value != b.Value)
            return a.Value < b.Value ? a : b;
        return new Bound(a.Value, a.Closed && b.Closed);
    }

    private static Bound LowerHull(Bound a, Bound b)
    {
        if (a.Value != b.Value)
            return a.Value < b.Value ? a : b;
        return new Bound(a.Value, a.Closed || b.Closed);
    }

    private static Bound UpperHull(Bound a, Bound b)
    {
        if (a.Value != b.Value)
            return a.Value > b.Value ? a : b;
        return new Bound(a.Value, a.Closed || b.Closed);
    }

    private readonly record struct Bound(long Value, bool Closed);
}
