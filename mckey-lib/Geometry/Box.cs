using System.Collections;

namespace McKeyLib.Geometry;

/// <summary>
/// Inclusive axis-aligned rectangle on the integer lattice.
/// </summary>
/// <remarks>
/// <para>
/// Named <see cref="Box"/> (not Rect) to match Kotlin/Scala mckey-lib.
/// In Rust the same type is <c>Rect</c> only because <c>Box</c> is reserved
/// by <c>std::boxed::Box</c> — that restriction does not apply in C#.
/// </para>
/// <para>
/// Corners <see cref="Min"/> and <see cref="Max"/> are <b>inclusive</b>
/// when non-empty. Empty: <c>Min</c> past <c>Max</c> on an axis (canonical
/// value is <see cref="Empty"/>). Used as union identity and failed
/// intersect / deflate result.
/// </para>
/// </remarks>
public readonly record struct Box(Pos Min, Pos Max) : IEnumerable<Pos>
{
    /// <summary>
    /// Canonical empty box (<see cref="IsEmpty"/> is true, <see cref="Area"/> is 0).
    /// </summary>
    public static Box Empty { get; } = new(new Pos(1, 1), new Pos(0, 0));

    /// <summary>
    /// Builds a box from two corners; normalizes so
    /// <c>Min = a.Min(b)</c>, <c>Max = a.Max(b)</c> (always non-empty).
    /// </summary>
    public static Box Of(Pos a, Pos b) => new(a.Min(b), a.Max(b));

    /// <summary>Box from origin <c>(0,0)</c> to <paramref name="p"/> (corners normalized).</summary>
    public static Box FromOrigin(Pos p) => Of(Pos.Zero, p);

    /// <summary>Single-cell box containing only <paramref name="p"/>.</summary>
    public static Box Single(Pos p) => new(p, p);

    /// <summary>
    /// Origin-aligned dense map bounds: <c>(0,0)..=(width-1, height-1)</c>.
    /// Returns <see cref="Empty"/> if <paramref name="width"/> or <paramref name="height"/> ≤ 0.
    /// </summary>
    public static Box FromSize(int width, int height)
    {
        if (width <= 0 || height <= 0)
            return Empty;
        return new(Pos.Zero, new Pos(width - 1, height - 1));
    }

    /// <summary>
    /// Smallest box containing every point; <see cref="Empty"/> if the sequence is empty.
    /// </summary>
    public static Box Bounding(IEnumerable<Pos> points)
    {
        ArgumentNullException.ThrowIfNull(points);
        using var it = points.GetEnumerator();
        if (!it.MoveNext())
            return Empty;

        var first = it.Current;
        var minX = first.X;
        var maxX = first.X;
        var minY = first.Y;
        var maxY = first.Y;
        while (it.MoveNext())
        {
            var p = it.Current;
            if (p.X < minX) minX = p.X;
            else if (p.X > maxX) maxX = p.X;
            if (p.Y < minY) minY = p.Y;
            else if (p.Y > maxY) maxY = p.Y;
        }

        return new(new Pos(minX, minY), new Pos(maxX, maxY));
    }

    /// <summary><c>true</c> when there are no lattice points (<c>Min</c> past <c>Max</c>).</summary>
    public bool IsEmpty => Min.X > Max.X || Min.Y > Max.Y;

    /// <summary>Negation of <see cref="IsEmpty"/>.</summary>
    public bool IsNonEmpty => !IsEmpty;

    /// <summary>Number of columns when non-empty; else 0.</summary>
    public int Width => IsEmpty ? 0 : Max.X - Min.X + 1;

    /// <summary>Number of rows when non-empty; else 0.</summary>
    public int Height => IsEmpty ? 0 : Max.Y - Min.Y + 1;

    /// <summary>Dimensions as <c>(Width, Height)</c>; <c>(0,0)</c> if empty.</summary>
    public Pos Dims => new(Width, Height);

    /// <summary>Lattice point count as <see cref="long"/>; 0 if empty.</summary>
    public long Area => (long)Width * Height;

    /// <summary>Inclusive containment of a point. Always <c>false</c> if empty.</summary>
    public bool Contains(Pos p) =>
        IsNonEmpty
        && p.X >= Min.X && p.X <= Max.X
        && p.Y >= Min.Y && p.Y <= Max.Y;

    /// <summary>
    /// Whether <paramref name="other"/> is completely inside this box.
    /// Empty ⊆ anything; non-empty is not ⊆ empty.
    /// </summary>
    public bool Contains(Box other)
    {
        if (other.IsEmpty)
            return true;
        if (IsEmpty)
            return false;
        return Contains(other.Min) && Contains(other.Max);
    }

    /// <summary>Axis-aligned union (smallest box covering both). <c>empty ∪ r = r</c>.</summary>
    public Box Union(Box other) => (IsEmpty, other.IsEmpty) switch
    {
        (true, true) => Empty,
        (true, false) => other,
        (false, true) => this,
        _ => new(Min.Min(other.Min), Max.Max(other.Max)),
    };

    /// <summary>Intersection; may be <see cref="Empty"/> if no overlap.</summary>
    public Box Intersect(Box other)
    {
        if (IsEmpty || other.IsEmpty)
            return Empty;
        var min = Min.Max(other.Min);
        var max = Max.Min(other.Max);
        var r = new Box(min, max);
        return r.IsEmpty ? Empty : r;
    }

    /// <summary>
    /// Expands to include <paramref name="p"/> (no-op if already contains).
    /// Empty + p = single cell.
    /// </summary>
    public Box ExpandToInclude(Pos p)
    {
        if (IsEmpty)
            return Single(p);
        if (Contains(p))
            return this;
        return new(Min.Min(p), Max.Max(p));
    }

    /// <summary>Grows by <paramref name="by"/> cells on every side. Empty stays empty.</summary>
    /// <exception cref="ArgumentOutOfRangeException">When <paramref name="by"/> is negative.</exception>
    public Box Inflate(int by)
    {
        if (by < 0)
            throw new ArgumentOutOfRangeException(nameof(by), by, "Inflate amount must be non-negative.");
        if (IsEmpty)
            return Empty;
        return new(
            new Pos(Min.X - by, Min.Y - by),
            new Pos(Max.X + by, Max.Y + by));
    }

    /// <summary>Shrinks by <paramref name="by"/> cells on every side; may become empty.</summary>
    /// <exception cref="ArgumentOutOfRangeException">When <paramref name="by"/> is negative.</exception>
    public Box Deflate(int by)
    {
        if (by < 0)
            throw new ArgumentOutOfRangeException(nameof(by), by, "Deflate amount must be non-negative.");
        if (IsEmpty)
            return Empty;
        var r = new Box(
            new Pos(Min.X + by, Min.Y + by),
            new Pos(Max.X - by, Max.Y - by));
        return r.IsEmpty ? Empty : r;
    }

    /// <summary>
    /// Four corners when non-empty: Min, (Max.X, Min.Y), Max, (Min.X, Max.Y).
    /// Empty → empty array.
    /// </summary>
    public Pos[] Corners()
    {
        if (IsEmpty)
            return [];
        return
        [
            Min,
            new Pos(Max.X, Min.Y),
            Max,
            new Pos(Min.X, Max.Y),
        ];
    }

    /// <summary>
    /// Number of boundary lattice points; 0 if empty.
    /// 1×1 → 1; otherwise <c>2*(w+h)-4</c> (corners once); thin strips counted fully.
    /// </summary>
    public long Perimeter()
    {
        var w = (long)Width;
        var h = (long)Height;
        if (w == 0 || h == 0)
            return 0;
        if (w == 1 && h == 1)
            return 1;
        if (w == 1)
            return h;
        if (h == 1)
            return w;
        return 2 * (w + h) - 4;
    }

    /// <summary>
    /// Enumerates all lattice points in row-major order (y outer, x inner).
    /// </summary>
    public IEnumerable<Pos> Positions()
    {
        if (IsEmpty)
            yield break;
        for (var y = Min.Y; y <= Max.Y; y++)
        for (var x = Min.X; x <= Max.X; x++)
            yield return new Pos(x, y);
    }

    /// <summary>
    /// Enumerates boundary cells only (no strict interior). Empty → empty.
    /// Order: top row L→R, right col top+1→bottom, bottom R−1→L, left bottom−1→top+1.
    /// </summary>
    public IEnumerable<Pos> EdgePositions()
    {
        if (IsEmpty)
            yield break;

        var w = Width;
        var h = Height;
        if (w == 1 && h == 1)
        {
            yield return Min;
            yield break;
        }

        if (h == 1)
        {
            for (var x = Min.X; x <= Max.X; x++)
                yield return new Pos(x, Min.Y);
            yield break;
        }

        if (w == 1)
        {
            for (var y = Min.Y; y <= Max.Y; y++)
                yield return new Pos(Min.X, y);
            yield break;
        }

        // top: y = Min.Y, x Min..Max
        for (var x = Min.X; x <= Max.X; x++)
            yield return new Pos(x, Min.Y);

        // right: x = Max.X, y Min+1..Max
        for (var y = Min.Y + 1; y <= Max.Y; y++)
            yield return new Pos(Max.X, y);

        // bottom: y = Max.Y, x Max-1..Min
        for (var x = Max.X - 1; x >= Min.X; x--)
            yield return new Pos(x, Max.Y);

        // left: x = Min.X, y Max-1..Min+1
        for (var y = Max.Y - 1; y > Min.Y; y--)
            yield return new Pos(Min.X, y);
    }

    /// <inheritdoc />
    public IEnumerator<Pos> GetEnumerator() => Positions().GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <inheritdoc />
    public override string ToString() =>
        IsEmpty ? "[]" : $"[{Min}:{Max}]";
}

/// <summary>Helpers for building boxes from point sequences.</summary>
public static class BoxExtensions
{
    /// <summary>Smallest box containing all points; <see cref="Box.Empty"/> if none.</summary>
    public static Box BoundingBox(this IEnumerable<Pos> points) => Box.Bounding(points);

    /// <summary>Whether this point lies inside <paramref name="box"/> (inclusive).</summary>
    public static bool In(this Pos p, Box box) => box.Contains(p);
}
