using McKeyLib.Geometry;
using McKeyLib.Grid;
using McKeyLib.Puzzle;
using McKeyLib.Puzzle.Runner;
using McKeyLib.Traverse;

namespace AocApp.Year2026.Day09;

public sealed class Day09() : Day<Mainboard>(2026, 9, "Peaceful Parlor")
{
    public override Mainboard Parse(string input) => Mainboard.Parse(input);

    public override Answer? Part1(Mainboard board) => board.PrintTime(singleLoop: false);

    public override Answer? Part2(Mainboard board) => board.PrintTime(singleLoop: true);

    public override IReadOnlyList<SampleTest> Tests =>
    [
        new(
            "Test1",
            """
            ...#..
            ......
            F...F.
            L..7..
            ......
            ...#..
            """,
            ExpectedPart1: 290521,
            ExpectedPart2: 662985),
        new(
            "Test2",
            """
            ..........
            .|.F..|...
            ..|....-..
            ...L.F-..J
            L...#...-.
            .....-...|
            ..7#L..|..
            |.........
            ..||..-.-.
            ..........
            """,
            ExpectedPart1: 1853455,
            ExpectedPart2: 2663193),
    ];

    public override ExpectedResult Expected => new(7968858132L, 8735546897L);

    /// <summary>IDE gutter ▶ — full day report (samples + real).</summary>
    public static void Main() => DayRunner.RunAndPrintDay(new Day09());
}

/// <summary>
/// Pipe parlor. Known bends fix their two edges; every other tile must end at degree 2.
/// Part 2 also forbids edges that would close a loop before the whole floor is one circuit.
/// </summary>
public sealed class Mainboard
{
    private static readonly Dictionary<char, Dir[]> Shapes = new()
    {
        ['|'] = [Dir.N, Dir.S],
        ['-'] = [Dir.W, Dir.E],
        ['F'] = [Dir.S, Dir.E],
        ['7'] = [Dir.S, Dir.W],
        ['L'] = [Dir.N, Dir.E],
        ['J'] = [Dir.N, Dir.W],
    };

    private readonly Pos[] _tiles;
    private readonly Dictionary<Pos, Edge[]> _edgesAt;
    private readonly Board _start;

    private Mainboard(Pos[] tiles, Dictionary<Pos, Edge[]> edgesAt, Board start)
    {
        _tiles = tiles;
        _edgesAt = edgesAt;
        _start = start;
    }

    public static Mainboard Parse(string input)
    {
        var grid = CharGrid.Parse(input);
        var tiles = new List<Pos>();
        foreach (var (pos, tile) in grid)
        {
            if (tile != '#')
                tiles.Add(pos);
        }

        var tileSet = tiles.ToHashSet();
        var edgesAt = new Dictionary<Pos, Edge[]>(tiles.Count);
        foreach (var pos in tiles)
        {
            var edges = new List<Edge>(4);
            foreach (var dir in Dirs.Axis)
            {
                var next = pos + dir;
                if (tileSet.Contains(next))
                    edges.Add(Edge.Of(pos, next));
            }

            edgesAt[pos] = edges.ToArray();
        }

        var on = new HashSet<Edge>();
        var off = new HashSet<Edge>();
        foreach (var (pos, tile) in grid)
        {
            if (!Shapes.TryGetValue(tile, out var dirs))
                continue;

            foreach (var dir in dirs)
                on.Add(Edge.Of(pos, pos + dir));

            foreach (var edge in edgesAt[pos])
            {
                if (!on.Contains(edge))
                    off.Add(edge);
            }
        }

        return new Mainboard(tiles.ToArray(), edgesAt, new Board(on, off));
    }

    public long PrintTime(bool singleLoop)
    {
        var board = _start.Clone();
        Repair(board, singleLoop);
        return Score(board);
    }

    /// <summary>
    /// Degree rules, applied until nothing moves:
    /// a tile that already has two pipes drops the rest;
    /// a tile that has no spare candidates must take every remaining edge.
    /// </summary>
    private static void Settle(Board board, IReadOnlyDictionary<Pos, Edge[]> edgesAt, Queue<Pos> todo)
    {
        Span<Edge> open = stackalloc Edge[4];
        while (todo.Count > 0)
        {
            var pos = todo.Dequeue();
            var edges = edgesAt[pos];
            var connected = 0;
            var openCount = 0;

            foreach (var edge in edges)
            {
                if (board.On.Contains(edge))
                    connected++;
                else if (!board.Off.Contains(edge))
                    open[openCount++] = edge;
            }

            if (openCount == 0)
                continue;

            var turnOn = connected != 2 && connected + openCount <= 2;
            if (connected != 2 && !turnOn)
                continue;

            var sink = turnOn ? board.On : board.Off;
            for (var i = 0; i < openCount; i++)
            {
                sink.Add(open[i]);
                todo.Enqueue(open[i].Other(pos));
            }
        }
    }

    /// <summary>
    /// Undecided edges whose ends already sit in the same pipe component.
    /// Keeping one would close a loop while another segment is still loose.
    /// </summary>
    private List<Edge> EarlyLoopEdges(Board board)
    {
        Neighbors<Pos> linked = pos =>
        {
            var next = new List<Pos>(2);
            foreach (var edge in _edgesAt[pos])
            {
                if (board.On.Contains(edge))
                    next.Add(edge.Other(pos));
            }

            return next;
        };

        var parts = Components.Find(_tiles, linked);
        if (parts.Count <= 1)
            return [];

        var segment = new Dictionary<Pos, int>(_tiles.Length);
        for (var id = 0; id < parts.Count; id++)
        {
            foreach (var pos in parts[id])
                segment[pos] = id;
        }

        var closing = new HashSet<Edge>();
        foreach (var pos in _tiles)
        {
            foreach (var edge in _edgesAt[pos])
            {
                if (board.On.Contains(edge) || board.Off.Contains(edge))
                    continue;
                if (segment[pos] == segment[edge.Other(pos)])
                    closing.Add(edge);
            }
        }

        return closing.ToList();
    }

    private void Repair(Board board, bool singleLoop)
    {
        var todo = new Queue<Pos>(_tiles);
        while (true)
        {
            Settle(board, _edgesAt, todo);
            if (!singleLoop)
                return;

            var closing = EarlyLoopEdges(board);
            if (closing.Count == 0)
                return;

            foreach (var edge in closing)
            {
                board.Off.Add(edge);
                todo.Enqueue(edge.Lo);
                todo.Enqueue(edge.Hi);
            }
        }
    }

    private long Score(Board board)
    {
        var sum = 0L;
        foreach (var pos in _tiles)
        {
            Dir first = default;
            Dir second = default;
            var count = 0;
            foreach (var edge in _edgesAt[pos])
            {
                if (!board.On.Contains(edge))
                    continue;

                if (!DirExtensions.TryBetween(pos, edge.Other(pos), out var dir))
                    throw new InvalidOperationException($"Edge {edge} is not a unit step.");

                if (count == 0)
                    first = dir;
                else
                    second = dir;
                count++;
            }

            if (count != 2)
                continue;

            sum += BaseTime(ShapeOf(first, second)) * (1L + pos.Y + 1000L * pos.X);
        }

        return sum;
    }

    private static char ShapeOf(Dir a, Dir b)
    {
        if ((int)a > (int)b)
            (a, b) = (b, a);

        return (a, b) switch
        {
            (Dir.N, Dir.S) => '|',
            (Dir.E, Dir.W) => '-',
            (Dir.E, Dir.S) => 'F',
            (Dir.S, Dir.W) => '7',
            (Dir.N, Dir.E) => 'L',
            (Dir.N, Dir.W) => 'J',
            _ => throw new InvalidOperationException($"No pipe for {a.ToShortString()} and {b.ToShortString()}."),
        };
    }

    private static int BaseTime(char shape) => shape switch
    {
        '|' => 2,
        '-' => 3,
        'F' => 5,
        '7' => 7,
        'L' => 11,
        'J' => 13,
        _ => throw new InvalidOperationException($"Unknown pipe '{shape}'."),
    };

    private readonly record struct Edge(Pos Lo, Pos Hi)
    {
        public static Edge Of(Pos a, Pos b) =>
            a.Y < b.Y || (a.Y == b.Y && a.X <= b.X) ? new Edge(a, b) : new Edge(b, a);

        public Pos Other(Pos pos) => pos == Lo ? Hi : Lo;
    }

    private sealed class Board(HashSet<Edge> on, HashSet<Edge> off)
    {
        public HashSet<Edge> On { get; } = on;
        public HashSet<Edge> Off { get; } = off;

        public Board Clone() => new(new HashSet<Edge>(On), new HashSet<Edge>(Off));
    }
}

//Year 2026 Day 09 : Peaceful Parlor
// === TEST: Test1 ===
//  [V] Part 1: 290521
//  [V] Part 2: 662985
// === TEST: Test2 ===
//  [V] Part 1: 1853455
//  [V] Part 2: 2663193
// === Running on Real Data ===
// Year 2026 Day 09 : Peaceful Parlor
//      Load  : [   3ms |   151KB ]
//      Parse : [  25ms |  4.62MB ]
//  [V] Part 1: [  35ms |  2.36MB ] -> 7968858132
//  [V] Part 2: [ 264ms |  5.26MB ] -> 8735546897
