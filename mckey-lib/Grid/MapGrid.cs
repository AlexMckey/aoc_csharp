using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using McKeyLib.Geometry;

namespace McKeyLib.Grid;

/// <summary>
/// Sparse map: <see cref="Dictionary{TKey,TValue}"/> of cells plus a geometric
/// <see cref="Bounds"/> envelope.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="Contains"/> means <b>key present</b>, not geometric membership.
/// Use <c>Bounds.Contains(p)</c> for the envelope (may include holes).
/// </para>
/// <para>
/// Mutable in place; <see cref="Clone"/> for snapshots.
/// </para>
/// </remarks>
public sealed class MapGrid<T> : IEnumerable<(Pos Pos, T Value)>
{
    private readonly Dictionary<Pos, T> _cells;

    private MapGrid(Dictionary<Pos, T> cells, Box bounds)
    {
        _cells = cells;
        Bounds = bounds;
    }

    /// <summary>Geometric envelope (may include holes / missing keys).</summary>
    public Box Bounds { get; private set; }

    /// <summary>Number of stored keys.</summary>
    public int Count => _cells.Count;

    public bool IsEmpty => _cells.Count == 0;

    // --- factories ----------------------------------------------------------

    /// <summary>New empty map (fresh instance — safe to mutate).</summary>
    public static MapGrid<T> Empty => new(new Dictionary<Pos, T>(), Box.Empty);

    /// <summary>Single-cell map.</summary>
    public static MapGrid<T> Single(Pos pos, T value)
    {
        var cells = new Dictionary<Pos, T> { [pos] = value };
        return new MapGrid<T>(cells, Box.Single(pos));
    }

    /// <summary>Build from entries; bounds = bounding box of keys.</summary>
    public static MapGrid<T> From(IEnumerable<(Pos Pos, T Value)> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        var cells = new Dictionary<Pos, T>();
        foreach (var (pos, value) in entries)
            cells[pos] = value;
        return FromDictionary(cells);
    }

    /// <summary>Build from dictionary; bounds = bounding box of keys (or explicit).</summary>
    public static MapGrid<T> From(IReadOnlyDictionary<Pos, T> cells, Box? bounds = null)
    {
        ArgumentNullException.ThrowIfNull(cells);
        var copy = new Dictionary<Pos, T>(cells);
        if (bounds is { } b)
        {
            if (copy.Count == 0)
                return Empty;
            if (b.IsEmpty || copy.Keys.Any(p => !b.Contains(p)))
                throw new ArgumentException("Bounds must cover all keys and be non-empty.", nameof(bounds));
            return new MapGrid<T>(copy, b);
        }
        return FromDictionary(copy);
    }

    /// <summary>
    /// Dense → sparse, keeping cells where <paramref name="keep"/> is true.
    /// Bounds = full dense rectangle (including holes).
    /// </summary>
    public static MapGrid<T> FromGrid(Grid<T> grid, Func<T, bool> keep)
    {
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(keep);
        if (grid.IsEmpty)
            return Empty;

        var cells = new Dictionary<Pos, T>();
        foreach (var (p, v) in grid)
        {
            if (keep(v))
                cells[p] = v;
        }

        var bounds = Box.FromSize(grid.Width, grid.Height);
        return new MapGrid<T>(cells, bounds);
    }

    private static MapGrid<T> FromDictionary(Dictionary<Pos, T> cells)
    {
        if (cells.Count == 0)
            return Empty;
        return new MapGrid<T>(cells, Box.Bounding(cells.Keys));
    }

    // --- access -------------------------------------------------------------

    /// <summary><c>true</c> if <paramref name="p"/> is a stored key.</summary>
    public bool Contains(Pos p) => _cells.ContainsKey(p);

    public bool TryGet(Pos p, [MaybeNullWhen(false)] out T value) =>
        _cells.TryGetValue(p, out value);

    public T GetOr(Pos p, T defaultValue) =>
        _cells.TryGetValue(p, out var v) ? v : defaultValue;

    /// <summary>
    /// Get throws if missing; set inserts/updates and expands <see cref="Bounds"/>.
    /// </summary>
    public T this[Pos p]
    {
        get => _cells[p];
        set
        {
            _cells[p] = value;
            Bounds = Bounds.ExpandToInclude(p);
        }
    }

    /// <summary>Insert/update; expands envelope. Returns previous value if any.</summary>
    public bool TryAdd(Pos p, T value)
    {
        if (!_cells.TryAdd(p, value))
            return false;
        Bounds = Bounds.ExpandToInclude(p);
        return true;
    }

    /// <summary>Remove key; recomputes envelope from remaining keys.</summary>
    public bool Remove(Pos p)
    {
        if (!_cells.Remove(p))
            return false;
        Bounds = _cells.Count == 0 ? Box.Empty : Box.Bounding(_cells.Keys);
        return true;
    }

    public void Clear()
    {
        _cells.Clear();
        Bounds = Box.Empty;
    }

    public MapGrid<T> Clone()
    {
        if (IsEmpty)
            return Empty;
        return new MapGrid<T>(new Dictionary<Pos, T>(_cells), Bounds);
    }

    // --- scan ---------------------------------------------------------------

    public Pos? Find(Func<T, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        foreach (var (p, v) in _cells)
        {
            if (predicate(v))
                return p;
        }
        return null;
    }

    public Pos? Find(T value) => Find(v => EqualityComparer<T>.Default.Equals(v, value));

    public IEnumerable<Pos> FindAll(Func<T, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        foreach (var (p, v) in _cells)
        {
            if (predicate(v))
                yield return p;
        }
    }

    public IEnumerable<Pos> FindAll(T value) =>
        FindAll(v => EqualityComparer<T>.Default.Equals(v, value));

    public int CountWhere(Func<T, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        var n = 0;
        foreach (var v in _cells.Values)
        {
            if (predicate(v))
                n++;
        }
        return n;
    }

    // --- map-aware ----------------------------------------------------------

    /// <summary>
    /// Neighbors that are <b>stored keys</b> and pass <paramref name="passable"/>.
    /// </summary>
    public List<Pos> Near(Pos p, ReadOnlySpan<Dir> dirs, Func<Pos, T, bool>? passable = null)
    {
        var result = new List<Pos>(dirs.Length);
        foreach (var d in dirs)
        {
            var n = p + d;
            if (!_cells.TryGetValue(n, out var cell))
                continue;
            if (passable is null || passable(n, cell))
                result.Add(n);
        }
        return result;
    }

    /// <summary>
    /// Cells from <paramref name="start"/> inclusive while each cell is a stored key.
    /// </summary>
    public IEnumerable<(Pos Pos, T Value)> Ray(Pos start, Dir d)
    {
        var p = start;
        while (_cells.TryGetValue(p, out var v))
        {
            yield return (p, v);
            p += d;
        }
    }

    // --- transforms ---------------------------------------------------------

    public MapGrid<U> Map<U>(Func<T, U> map)
    {
        ArgumentNullException.ThrowIfNull(map);
        if (IsEmpty)
            return MapGrid<U>.Empty;
        var cells = new Dictionary<Pos, U>(_cells.Count);
        foreach (var (p, v) in _cells)
            cells[p] = map(v);
        return new MapGrid<U>(cells, Bounds);
    }

    public MapGrid<U> MapPos<U>(Func<Pos, T, U> map)
    {
        ArgumentNullException.ThrowIfNull(map);
        if (IsEmpty)
            return MapGrid<U>.Empty;
        var cells = new Dictionary<Pos, U>(_cells.Count);
        foreach (var (p, v) in _cells)
            cells[p] = map(p, v);
        return new MapGrid<U>(cells, Bounds);
    }

    /// <summary>Shift all keys by <paramref name="delta"/>; envelope follows.</summary>
    public MapGrid<T> Translate(Pos delta)
    {
        if (IsEmpty || delta == Pos.Zero)
            return Clone();
        var cells = new Dictionary<Pos, T>(_cells.Count);
        foreach (var (p, v) in _cells)
            cells[p + delta] = v;
        return FromDictionary(cells);
    }

    /// <summary>Union; <paramref name="other"/> wins on key conflict.</summary>
    public MapGrid<T> Merge(MapGrid<T> other)
    {
        ArgumentNullException.ThrowIfNull(other);
        if (other.IsEmpty)
            return Clone();
        if (IsEmpty)
            return other.Clone();
        var cells = new Dictionary<Pos, T>(_cells);
        foreach (var (p, v) in other._cells)
            cells[p] = v;
        return FromDictionary(cells);
    }

    /// <summary>
    /// Dense grid covering <see cref="Bounds"/>, origin rebased to <see cref="Pos.Zero"/>.
    /// Missing keys filled with <paramref name="fill"/>.
    /// </summary>
    public Grid<T> ToGrid(T fill)
    {
        if (Bounds.IsEmpty)
            return Grid<T>.Empty;
        var w = Bounds.Width;
        var h = Bounds.Height;
        var min = Bounds.Min;
        return Grid<T>.FillWith(w, h, p =>
        {
            var abs = new Pos(min.X + p.X, min.Y + p.Y);
            return _cells.TryGetValue(abs, out var v) ? v : fill;
        });
    }

    /// <summary>Render envelope; missing cells as <paramref name="missing"/>.</summary>
    public string Render(Func<T, char>? paint = null, char missing = '.')
    {
        if (Bounds.IsEmpty)
            return string.Empty;
        paint ??= DefaultPaint;
        var sb = new StringBuilder();
        var min = Bounds.Min;
        var max = Bounds.Max;
        for (var y = min.Y; y <= max.Y; y++)
        {
            if (y > min.Y)
                sb.AppendLine();
            for (var x = min.X; x <= max.X; x++)
            {
                var p = new Pos(x, y);
                sb.Append(_cells.TryGetValue(p, out var v) ? paint(v) : missing);
            }
        }
        return sb.ToString();
    }

    public override string ToString() =>
        IsEmpty ? "MapGrid(empty)" : $"MapGrid({Count} cells, {Bounds})";

    public IEnumerator<(Pos Pos, T Value)> GetEnumerator()
    {
        foreach (var (p, v) in _cells)
            yield return (p, v);
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private static char DefaultPaint(T value)
    {
        if (value is char c)
            return c;
        var s = value?.ToString();
        return string.IsNullOrEmpty(s) ? '?' : s[0];
    }
}

/// <summary>Char sparse parse helpers.</summary>
public static class CharMapGrid
{
    /// <summary>
    /// Parse lines; skip chars for which <paramref name="skip"/> is true.
    /// Envelope = full input rectangle (holes allowed).
    /// </summary>
    public static MapGrid<char> ParseSkip(string text, Func<char, bool>? skip = null)
    {
        ArgumentNullException.ThrowIfNull(text);
        skip ??= static c => c is '.' or ' ';
        var lines = new List<string>();
        using var reader = new StringReader(text);
        while (reader.ReadLine() is { } line)
            lines.Add(line);
        return ParseSkipLines(lines, skip);
    }

    /// <summary>
    /// Parse lines; skip chars for which <paramref name="skip"/> is true.
    /// Envelope = full input rectangle <c>(0,0)..=(w-1,h-1)</c>.
    /// </summary>
    public static MapGrid<char> ParseSkipLines(IEnumerable<string> lines, Func<char, bool> skip)
    {
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentNullException.ThrowIfNull(skip);

        var rowList = lines.ToList();
        if (rowList.Count == 0)
            return MapGrid<char>.Empty;

        var height = rowList.Count;
        var width = rowList.Max(static l => l.Length);
        if (width == 0)
            return MapGrid<char>.Empty;

        var cells = new Dictionary<Pos, char>();
        for (var y = 0; y < height; y++)
        {
            var line = rowList[y];
            for (var x = 0; x < line.Length; x++)
            {
                var ch = line[x];
                if (!skip(ch))
                    cells[new Pos(x, y)] = ch;
            }
        }

        var bounds = Box.FromSize(width, height);
        return MapGrid<char>.From(cells, bounds);
    }
}
