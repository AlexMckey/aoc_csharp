using System.Collections;
using System.Text;
using McKeyLib.Geometry;

namespace McKeyLib.Grid;

/// <summary>
/// Dense rectangular map. Top-left is <see cref="Pos.Zero"/>. Row-major:
/// index = <c>y * Width + x</c>. Mutable in place; use <see cref="Clone"/> for snapshots.
/// </summary>
/// <remarks>
/// <see cref="Contains"/> is geometric (in-bounds). Pathfinding is not on this type —
/// use <see cref="Near"/> at the call site / future Traverse module.
/// </remarks>
public sealed class Grid<T> : IEnumerable<(Pos Pos, T Value)>
{
    private readonly T[] _data;

    private Grid(int width, int height, T[] data)
    {
        Width = width;
        Height = height;
        _data = data;
    }

    public int Width { get; }
    public int Height { get; }

    /// <summary>Inclusive bounds <c>(0,0)..=(W-1,H-1)</c>, or empty if zero-sized.</summary>
    public Box Bounds => Box.FromSize(Width, Height);

    public bool IsEmpty => _data.Length == 0;

    public int Area => _data.Length;

    // --- factories ----------------------------------------------------------

    /// <summary>Empty <c>0×0</c> grid (shared; zero-size, not mutable in practice).</summary>
    public static Grid<T> Empty { get; } = new(0, 0, Array.Empty<T>());

    /// <summary>Fill every cell with <paramref name="value"/>.</summary>
    public static Grid<T> Fill(int width, int height, T value)
    {
        ValidateDims(width, height);
        if (width == 0 || height == 0)
            return Empty;
        var data = new T[checked(width * height)];
        Array.Fill(data, value);
        return new Grid<T>(width, height, data);
    }

    /// <summary>Build each cell via <paramref name="factory"/> (row-major).</summary>
    public static Grid<T> FillWith(int width, int height, Func<Pos, T> factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        ValidateDims(width, height);
        if (width == 0 || height == 0)
            return Empty;
        var area = checked(width * height);
        var data = new T[area];
        for (var i = 0; i < area; i++)
        {
            var x = i % width;
            var y = i / width;
            data[i] = factory(new Pos(x, y));
        }
        return new Grid<T>(width, height, data);
    }

    /// <summary>From rectangular rows (equal lengths). Empty input → empty grid.</summary>
    public static Grid<T> FromRows(IEnumerable<IEnumerable<T>> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        var data = new List<T>();
        int? width = null;
        var height = 0;
        foreach (var row in rows)
        {
            ArgumentNullException.ThrowIfNull(row);
            var rowLen = 0;
            foreach (var cell in row)
            {
                data.Add(cell);
                rowLen++;
            }
            if (width is null)
                width = rowLen;
            else if (width != rowLen)
                throw new ArgumentException("All rows must have equal width.", nameof(rows));
            height++;
        }

        width ??= 0;
        if (height == 0 || width == 0)
            return Empty;
        return new Grid<T>(width.Value, height, data.ToArray());
    }

    /// <summary>Flat row-major buffer; length must be <c>width * height</c>.</summary>
    public static Grid<T> FromValues(int width, int height, ReadOnlySpan<T> values)
    {
        ValidateDims(width, height);
        var area = width == 0 || height == 0 ? 0 : checked(width * height);
        if (values.Length != area)
            throw new ArgumentException(
                $"Expected {area} values for {width}x{height} grid, got {values.Length}.",
                nameof(values));
        if (area == 0)
            return Empty;
        var data = new T[area];
        values.CopyTo(data);
        return new Grid<T>(width, height, data);
    }

    /// <summary>Flat row-major buffer (enumerable overload).</summary>
    public static Grid<T> FromValues(int width, int height, IEnumerable<T> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        return FromValues(width, height, values.ToArray().AsSpan());
    }

    // --- access -------------------------------------------------------------

    /// <summary><c>true</c> when <paramref name="p"/> is in <c>[0,W)×[0,H)</c>.</summary>
    public bool Contains(Pos p) =>
        p.X >= 0 && p.Y >= 0 && p.X < Width && p.Y < Height;

    /// <summary>Indexer; throws if out of bounds.</summary>
    public T this[Pos p]
    {
        get
        {
            EnsureInBounds(p);
            return _data[IndexUnchecked(p)];
        }
        set
        {
            EnsureInBounds(p);
            _data[IndexUnchecked(p)] = value;
        }
    }

    public bool TryGet(Pos p, out T value)
    {
        if (!Contains(p))
        {
            value = default!;
            return false;
        }
        value = _data[IndexUnchecked(p)];
        return true;
    }

    public T GetOr(Pos p, T defaultValue) =>
        TryGet(p, out var v) ? v : defaultValue;

    /// <summary>Row-major index, or <c>-1</c> if out of bounds.</summary>
    public int IndexOf(Pos p) => Contains(p) ? IndexUnchecked(p) : -1;

    /// <summary>Position for a linear index in <c>[0, Area)</c>.</summary>
    public Pos PosAt(int index)
    {
        if ((uint)index >= (uint)_data.Length)
            throw new ArgumentOutOfRangeException(nameof(index));
        return new Pos(index % Width, index / Width);
    }

    /// <summary>Underlying storage as span (advanced / zero-alloc visited patterns).</summary>
    public ReadOnlySpan<T> AsSpan() => _data;

    /// <summary>Mutable span of the underlying storage.</summary>
    public Span<T> AsSpanMut() => _data;

    // --- mutation helpers ---------------------------------------------------

    public Grid<T> Clone()
    {
        if (IsEmpty)
            return Empty;
        var copy = new T[_data.Length];
        Array.Copy(_data, copy, _data.Length);
        return new Grid<T>(Width, Height, copy);
    }

    public void FillAll(T value) => Array.Fill(_data, value);

    // --- scan ---------------------------------------------------------------

    public Pos? Find(Func<T, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        for (var i = 0; i < _data.Length; i++)
        {
            if (predicate(_data[i]))
                return PosAt(i);
        }
        return null;
    }

    public Pos? Find(T value) => Find(v => EqualityComparer<T>.Default.Equals(v, value));

    public IEnumerable<Pos> FindAll(Func<T, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        for (var i = 0; i < _data.Length; i++)
        {
            if (predicate(_data[i]))
                yield return PosAt(i);
        }
    }

    public IEnumerable<Pos> FindAll(T value) =>
        FindAll(v => EqualityComparer<T>.Default.Equals(v, value));

    public int Count(Func<T, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        var n = 0;
        foreach (var v in _data)
        {
            if (predicate(v))
                n++;
        }
        return n;
    }

    public int Count(T value) => Count(v => EqualityComparer<T>.Default.Equals(v, value));

    // --- map-aware ----------------------------------------------------------

    /// <summary>
    /// Neighbors of <paramref name="p"/> along <paramref name="dirs"/> that stay in bounds
    /// and pass <paramref name="passable"/> (default: all in-bounds).
    /// </summary>
    public List<Pos> Near(Pos p, ReadOnlySpan<Dir> dirs, Func<Pos, T, bool>? passable = null)
    {
        var result = new List<Pos>(dirs.Length);
        foreach (var d in dirs)
        {
            var n = p + d;
            if (!TryGet(n, out var cell))
                continue;
            if (passable is null || passable(n, cell))
                result.Add(n);
        }
        return result;
    }

    /// <summary>
    /// Cells from <paramref name="start"/> inclusive, walking <paramref name="dir"/>,
    /// until out of bounds. Word-search / beam rays.
    /// </summary>
    public IEnumerable<(Pos Pos, T Value)> Ray(Pos start, Dir d)
    {
        var p = start;
        while (TryGet(p, out var v))
        {
            yield return (p, v);
            p += d;
        }
    }

    // --- transform (new grid) -----------------------------------------------

    public Grid<U> Map<U>(Func<T, U> map)
    {
        ArgumentNullException.ThrowIfNull(map);
        if (IsEmpty)
            return Grid<U>.Empty;
        var data = new U[_data.Length];
        for (var i = 0; i < _data.Length; i++)
            data[i] = map(_data[i]);
        return new Grid<U>(Width, Height, data);
    }

    public Grid<U> MapPos<U>(Func<Pos, T, U> map)
    {
        ArgumentNullException.ThrowIfNull(map);
        if (IsEmpty)
            return Grid<U>.Empty;
        var data = new U[_data.Length];
        for (var i = 0; i < _data.Length; i++)
            data[i] = map(PosAt(i), _data[i]);
        return new Grid<U>(Width, Height, data);
    }

    // --- rows / render ------------------------------------------------------

    public ReadOnlySpan<T> Row(int y)
    {
        if (y < 0 || y >= Height || Width == 0)
            throw new ArgumentOutOfRangeException(nameof(y));
        return _data.AsSpan(y * Width, Width);
    }

    /// <summary>Render grid; default paint uses <see cref="object.ToString"/> first char or <c>'?'</c>.</summary>
    public string Render(Func<T, char>? paint = null)
    {
        if (IsEmpty)
            return string.Empty;
        paint ??= DefaultPaint;
        var sb = new StringBuilder(Height * (Width + 1));
        for (var y = 0; y < Height; y++)
        {
            if (y > 0)
                sb.AppendLine();
            for (var x = 0; x < Width; x++)
                sb.Append(paint(_data[y * Width + x]));
        }
        return sb.ToString();
    }

    public override string ToString() =>
        IsEmpty ? "Grid(0x0)" : $"Grid({Width}x{Height})";

    // --- enumerate ----------------------------------------------------------

    public IEnumerator<(Pos Pos, T Value)> GetEnumerator()
    {
        for (var i = 0; i < _data.Length; i++)
            yield return (PosAt(i), _data[i]);
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    // --- private ------------------------------------------------------------

    private int IndexUnchecked(Pos p) => p.Y * Width + p.X;

    private void EnsureInBounds(Pos p)
    {
        if (!Contains(p))
            throw new ArgumentOutOfRangeException(nameof(p), p, $"Outside {Width}x{Height} grid.");
    }

    private static void ValidateDims(int width, int height)
    {
        if (width < 0 || height < 0)
            throw new ArgumentOutOfRangeException($"Dimensions must be non-negative, got {width}x{height}.");
    }

    private static char DefaultPaint(T value)
    {
        if (value is char c)
            return c;
        var s = value?.ToString();
        return string.IsNullOrEmpty(s) ? '?' : s[0];
    }
}

/// <summary>Char-grid parse helpers.</summary>
public static class CharGrid
{
    /// <summary>Parse multiline text (newline-separated, equal-width rows preferred).</summary>
    public static Grid<char> Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var lines = SplitLines(text);
        return ParseLines(lines);
    }

    /// <summary>Parse sequence of equal-width lines into a char grid.</summary>
    public static Grid<char> ParseLines(IEnumerable<string> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);
        var rowList = new List<string>();
        foreach (var line in lines)
        {
            if (line is null)
                throw new ArgumentException("Line cannot be null.", nameof(lines));
            rowList.Add(line);
        }

        if (rowList.Count == 0)
            return Grid<char>.Empty;

        var width = rowList.Max(static l => l.Length);
        if (width == 0)
            return Grid<char>.Empty;

        // Pad shorter rows with spaces (rare; equal width is the common case).
        var data = new char[checked(width * rowList.Count)];
        for (var y = 0; y < rowList.Count; y++)
        {
            var line = rowList[y];
            for (var x = 0; x < width; x++)
                data[y * width + x] = x < line.Length ? line[x] : ' ';
        }
        return Grid<char>.FromValues(width, rowList.Count, data);
    }

    private static List<string> SplitLines(string text)
    {
        var lines = new List<string>();
        using var reader = new StringReader(text);
        while (reader.ReadLine() is { } line)
            lines.Add(line);
        // Drop a single trailing empty line often left by multiline raw strings ending with \n
        // but keep internal empties only if they are part of the map (usually not).
        // AoC inputs typically have no trailing blank; if all lines empty → empty grid via width 0.
        return lines;
    }
}
