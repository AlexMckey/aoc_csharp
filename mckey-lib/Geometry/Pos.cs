using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using McKeyLib.AocParse;

namespace McKeyLib.Geometry;

/// <summary>
/// 2D integer point / vector for AoC grids.
/// Grid convention: <b>x</b> right, <b>y</b> down. Rotations use that convention
/// (see <see cref="RotL()"/> / <see cref="RotR()"/>).
/// </summary>
/// <remarks>
/// Neighbors: use <see cref="Dirs.Axis"/> / <see cref="Dirs.All8"/> with <c>p + d</c>.
/// Map-aware near belongs on a future Grid type. No natural sort order —
/// use <c>OrderBy(p =&gt; p.Y).ThenBy(p =&gt; p.X)</c> for reading order.
/// </remarks>
[SelfDelimited]
public readonly record struct Pos(int X, int Y)
{
    /// <summary>Origin <c>(0, 0)</c>.</summary>
    public static Pos Zero { get; } = new(0, 0);

    // --- arithmetic ---------------------------------------------------------

    public static Pos operator +(Pos a, Pos b) => new(a.X + b.X, a.Y + b.Y);
    public static Pos operator -(Pos a, Pos b) => new(a.X - b.X, a.Y - b.Y);
    public static Pos operator -(Pos a) => new(-a.X, -a.Y);
    public static Pos operator *(Pos a, int k) => new(a.X * k, a.Y * k);
    public static Pos operator *(int k, Pos a) => new(a.X * k, a.Y * k);

    /// <summary>Component-wise truncating division toward zero.</summary>
    /// <exception cref="DivideByZeroException">When <paramref name="k"/> is 0.</exception>
    public static Pos operator /(Pos a, int k)
    {
        if (k == 0)
            throw new DivideByZeroException("Pos division by zero.");
        return new(a.X / k, a.Y / k);
    }

    public static Pos operator +(Pos p, Dir d) => p + d.Offset();
    public static Pos operator -(Pos p, Dir d) => p - d.Offset();

    // --- component-wise -----------------------------------------------------

    /// <summary>Component-wise absolute value.</summary>
    public Pos Abs() => new(Math.Abs(X), Math.Abs(Y));

    /// <summary>Component-wise signum: each axis in <c>{-1, 0, 1}</c>.</summary>
    public Pos Sign() => new(Math.Sign(X), Math.Sign(Y));

    /// <summary>Swaps <see cref="X"/> and <see cref="Y"/>.</summary>
    public Pos Swap() => new(Y, X);

    /// <summary>Component-wise minimum.</summary>
    public Pos Min(Pos other) => new(Math.Min(X, other.X), Math.Min(Y, other.Y));

    /// <summary>Component-wise maximum.</summary>
    public Pos Max(Pos other) => new(Math.Max(X, other.X), Math.Max(Y, other.Y));

    // --- distances / products -----------------------------------------------

    /// <summary>Manhattan distance <c>|dx| + |dy|</c> (via <see cref="long"/>).</summary>
    public long Manhattan(Pos other = default)
    {
        var dx = (long)X - other.X;
        var dy = (long)Y - other.Y;
        return Math.Abs(dx) + Math.Abs(dy);
    }

    /// <summary>Chebyshev (king-move) distance: <c>max(|dx|, |dy|)</c>.</summary>
    public long Chebyshev(Pos other = default)
    {
        var dx = Math.Abs((long)X - other.X);
        var dy = Math.Abs((long)Y - other.Y);
        return Math.Max(dx, dy);
    }

    /// <summary>Squared Euclidean distance (no floating point).</summary>
    public long DistSq(Pos other = default)
    {
        var dx = (long)X - other.X;
        var dy = (long)Y - other.Y;
        return dx * dx + dy * dy;
    }

    /// <summary>Dot product as <see cref="long"/>.</summary>
    public long Dot(Pos other) => (long)X * other.X + (long)Y * other.Y;

    /// <summary>2D cross product (z-component): <c>x*oy - y*ox</c>.</summary>
    public long Cross(Pos other) => (long)X * other.Y - (long)Y * other.X;

    // --- rotations (grid: y down) -------------------------------------------

    /// <summary>90° left (CCW) in grid coords (y down): <c>(x,y) → (y, -x)</c>.</summary>
    public Pos RotL() => new(Y, -X);

    /// <summary>90° right (CW) in grid coords (y down): <c>(x,y) → (-y, x)</c>.</summary>
    public Pos RotR() => new(-Y, X);

    /// <summary>180° rotation: <c>(-x, -y)</c>.</summary>
    public Pos Flip() => new(-X, -Y);

    /// <summary>Applies <see cref="RotL()"/> <paramref name="n"/> times (<c>n</c> mod 4, Euclidean).</summary>
    public Pos RotL(int n) => (n.Mod(4)) switch
    {
        1 => RotL(),
        2 => Flip(),
        3 => RotR(),
        _ => this,
    };

    /// <summary>Applies <see cref="RotR()"/> <paramref name="n"/> times (<c>n</c> mod 4, Euclidean).</summary>
    public Pos RotR(int n) => (n.Mod(4)) switch
    {
        1 => RotR(),
        2 => Flip(),
        3 => RotL(),
        _ => this,
    };

    // --- wrap / bounds ------------------------------------------------------

    /// <summary>
    /// Positive per-axis modulo (torus wrap). Result coords in
    /// <c>[0, size.X)</c> and <c>[0, size.Y)</c>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">When a size component is ≤ 0.</exception>
    public Pos Wrap(Pos size)
    {
        if (size.X <= 0 || size.Y <= 0)
            throw new ArgumentOutOfRangeException(nameof(size), size, "Wrap size components must be > 0.");
        return new(X.Mod(size.X), Y.Mod(size.Y));
    }

    /// <summary>
    /// Half-open origin-aligned bounds: <c>0 ≤ x &lt; size.X &amp;&amp; 0 ≤ y &lt; size.Y</c>.
    /// <paramref name="size"/> is width/height, not an inclusive max corner.
    /// </summary>
    public bool InSize(Pos size) =>
        X >= 0 && Y >= 0 && X < size.X && Y < size.Y;

    // --- pack ---------------------------------------------------------------

    /// <summary>
    /// Packs into a <see cref="ulong"/> key: <c>(uint)x &lt;&lt; 32 | (uint)y</c> (bitcast).
    /// Useful for huge <see cref="HashSet{T}"/> floods; inverse is <see cref="Unpack"/>.
    /// </summary>
    public ulong Pack() => ((ulong)(uint)X << 32) | (uint)Y;

    /// <summary>Inverse of <see cref="Pack"/>.</summary>
    public static Pos Unpack(ulong key) =>
        new((int)(key >> 32), (int)key);

    // --- parse / display ----------------------------------------------------

    /// <inheritdoc />
    public override string ToString() =>
        string.Create(CultureInfo.InvariantCulture, $"({X},{Y})");

    /// <summary>
    /// Parses <c>"x,y"</c>, <c>"x;y"</c>, <c>"(x,y)"</c>, or <c>"(x;y)"</c> with optional whitespace.
    /// </summary>
    public static bool TryParse([NotNullWhen(true)] string? s, out Pos result)
    {
        result = default;
        if (string.IsNullOrWhiteSpace(s))
            return false;

        var span = s.AsSpan().Trim();
        if (span is ['(', .., ')'])
            span = span[1..^1].Trim();

        var sep = span.IndexOfAny(',', ';');
        if (sep < 0)
            return false;

        var xs = span[..sep].Trim();
        var ys = span[(sep + 1)..].Trim();
        if (!int.TryParse(xs, NumberStyles.Integer, CultureInfo.InvariantCulture, out var x))
            return false;
        if (!int.TryParse(ys, NumberStyles.Integer, CultureInfo.InvariantCulture, out var y))
            return false;

        result = new(x, y);
        return true;
    }

    /// <summary>Parses a position; throws if invalid.</summary>
    /// <exception cref="FormatException">When the string is not a valid position.</exception>
    public static Pos Parse(string s) =>
        TryParse(s, out var p)
            ? p
            : throw new FormatException($"Failed to parse Pos: '{s}'.");
}

/// <summary>Euclidean non-negative modulo helpers for geometry.</summary>
file static class IntMod
{
    /// <summary>Euclidean mod: result in <c>[0, m)</c> for <c>m &gt; 0</c>.</summary>
    public static int Mod(this int n, int m)
    {
        var r = n % m;
        return r < 0 ? r + m : r;
    }
}
