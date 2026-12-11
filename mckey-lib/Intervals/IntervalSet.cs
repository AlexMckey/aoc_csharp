namespace McKeyLib.Intervals;

/// <summary>
/// Disjoint integer intervals, sorted and merged. Adjacent components are one interval.
/// </summary>
public sealed class IntervalSet
{
    public static IntervalSet Empty { get; } = new([]);

    private readonly Interval[] _intervals;

    private IntervalSet(Interval[] intervals) => _intervals = intervals;

    public bool IsEmpty => _intervals.Length == 0;

    public int Count => _intervals.Length;

    public long Length
    {
        get
        {
            var total = 0L;
            foreach (var interval in _intervals)
                total = checked(total + interval.Length);
            return total;
        }
    }

    public static IntervalSet Single(Interval interval) =>
        interval.IsEmpty ? Empty : new IntervalSet([interval]);

    public IntervalSet Shift(long delta)
    {
        if (delta == 0 || IsEmpty)
            return this;

        var shifted = new Interval[_intervals.Length];
        for (var i = 0; i < _intervals.Length; i++)
            shifted[i] = _intervals[i].Shift(delta);
        return new IntervalSet(shifted);
    }

    /// <summary>Maps every bound <c>p</c> to <c>origin - p</c> and restores ascending order.</summary>
    public IntervalSet Reflect(long origin)
    {
        if (IsEmpty)
            return this;

        var reflected = new Interval[_intervals.Length];
        for (var i = 0; i < _intervals.Length; i++)
            reflected[_intervals.Length - 1 - i] = _intervals[i].Reflect(origin);
        return new IntervalSet(reflected);
    }

    public IntervalSet Below(long point) => SplitBefore(point).Left;

    public IntervalSet AtMost(long point) => SplitAfter(point).Left;

    public IntervalSet AtLeast(long point) => SplitBefore(point).Right;

    public IntervalSet Above(long point) => SplitAfter(point).Right;

    public IntervalSet Union(IntervalSet that)
    {
        if (IsEmpty)
            return that;
        if (that.IsEmpty)
            return this;

        var a = _intervals;
        var b = that._intervals;
        var acc = new List<Interval>(a.Length + b.Length);
        var i = 0;
        var j = 0;
        var current = Next(a, b, ref i, ref j);
        while (i < a.Length || j < b.Length)
        {
            var next = Next(a, b, ref i, ref j);
            if (current.TryMerge(next, out var merged))
                current = merged;
            else
            {
                acc.Add(current);
                current = next;
            }
        }

        acc.Add(current);
        return new IntervalSet([.. acc]);
    }

    public override string ToString() =>
        IsEmpty ? "{}" : "{" + string.Join(", ", _intervals) + "}";

    private (IntervalSet Left, IntervalSet Right) SplitBefore(long point) => Split(point, before: true);

    private (IntervalSet Left, IntervalSet Right) SplitAfter(long point) => Split(point, before: false);

    private (IntervalSet Left, IntervalSet Right) Split(long point, bool before)
    {
        if (IsEmpty)
            return (Empty, Empty);

        var left = new List<Interval>();
        var right = new List<Interval>();
        foreach (var interval in _intervals)
        {
            var (lo, hi) = before
                ? (interval.Below(point), interval.AtLeast(point))
                : (interval.AtMost(point), interval.Above(point));
            if (!lo.IsEmpty)
                left.Add(lo);
            if (!hi.IsEmpty)
                right.Add(hi);
        }

        return (From(left), From(right));
    }

    private static Interval Next(Interval[] a, Interval[] b, ref int i, ref int j)
    {
        if (j >= b.Length || (i < a.Length && Interval.CompareStart(a[i], b[j]) <= 0))
            return a[i++];
        return b[j++];
    }

    private static IntervalSet From(List<Interval> intervals) =>
        intervals.Count == 0 ? Empty : new IntervalSet([.. intervals]);
}
