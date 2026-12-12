using McKeyLib.AocParse;
using McKeyLib.Geometry;
using McKeyLib.Grid;
using McKeyLib.Puzzle;
using McKeyLib.Puzzle.Runner;
using McKeyLib.Traverse;

namespace AocApp.Year2026.Day12;

/// <summary>Unordered pair of cardinal sides. Same key for <c>(W, E)</c> and <c>(E, W)</c>.</summary>
public readonly record struct SidePair(Dir A, Dir B)
{
    public static SidePair Of(Dir a, Dir b) => a <= b ? new(a, b) : new(b, a);
}

/// <summary>Door-to-door travel cost inside one room, keyed by the two sides.</summary>
public sealed class ExitDistances : Dictionary<SidePair, long>;

[Fmt("Room \"{name}\":\n\n{rec}\n\n{mun}")]
public sealed record Room(char Name, Grid<char> Rec, Grid<char> Mun)
{
    private readonly record struct Portal(Dir From, Pos At);

    /// <summary>Steps between open doors of the mundane maze.</summary>
    public ExitDistances ExitDistances()
    {
        var doors = new List<(Dir Side, Pos Pos)>(4);
        foreach (var side in Dirs.Axis)
        {
            var pos = Door(side, Mun);
            if (Mun[pos] != '#')
                doors.Add((side, pos));
        }

        Neighbors<Pos> open = p => Mun.Near(p, Dirs.Axis, static (_, cell) => cell != '#');
        var distances = new ExitDistances();
        for (var i = 0; i < doors.Count; i++)
        {
            for (var j = i + 1; j < doors.Count; j++)
            {
                var (sideA, posA) = doors[i];
                var (sideB, posB) = doors[j];
                var path = Bfs.Search(posA, open, posB);
                if (path.Found)
                    distances[SidePair.Of(sideA, sideB)] = path.Dist[posB];
            }
        }

        return distances;
    }

    /// <summary>
    /// Steps between sides when every cell of <see cref="Rec"/> is itself a room
    /// whose door-to-door costs are <paramref name="costs"/>.
    /// </summary>
    public ExitDistances Exits(IReadOnlyDictionary<char, ExitDistances> costs)
    {
        var distances = new ExitDistances();
        var sides = Dirs.Axis;
        for (var i = 0; i < sides.Length; i++)
        {
            for (var j = i + 1; j < sides.Length; j++)
            {
                var a = sides[i];
                var b = sides[j];
                var dist = Shorter(Cross(a, b, costs), Cross(b, a, costs));
                if (dist is { } d)
                    distances[SidePair.Of(a, b)] = d;
            }
        }

        return distances;
    }

    /// <summary>
    /// Shortest walk from the <paramref name="entry"/> door to the <paramref name="exit"/> door.
    /// Each hop pays the sub-room's internal cost plus one step into the next cell.
    /// The final outside step is not part of this room's length.
    /// </summary>
    private long? Cross(Dir entry, Dir exit, IReadOnlyDictionary<char, ExitDistances> costs)
    {
        var moves = new List<(Portal Neighbor, long Cost)>(4);
        NeighborsWithCost<Portal> neighbors = state =>
        {
            moves.Clear();
            var (fromDir, curPos) = state;
            if (!Rec.Contains(curPos))
                return moves;

            var table = costs[Rec[curPos]];
            foreach (var dir in Dirs.Axis)
            {
                if (!table.TryGetValue(SidePair.Of(fromDir, dir), out var dist))
                    continue;
                moves.Add((new Portal(dir.Flip(), curPos + dir), dist + 1));
            }

            return moves;
        };

        var start = new Portal(entry, Door(entry, Rec));
        var goal = new Portal(exit.Flip(), Door(exit, Rec) + exit);
        var path = Dijkstra.Search(start, neighbors, goal);
        return path.Found ? path.Dist[goal] - 1 : null;
    }

    private static long? Shorter(long? left, long? right)
    {
        if (left is null)
            return right;
        if (right is null)
            return left;
        return Math.Min(left.Value, right.Value);
    }

    private static Pos Door(Dir side, Grid<char> grid)
    {
        var center = new Pos(grid.Width, grid.Height) / 2;
        return side switch
        {
            Dir.W => new Pos(0, center.Y),
            Dir.E => new Pos(grid.Width - 1, center.Y),
            Dir.N => new Pos(center.X, 0),
            Dir.S => new Pos(center.X, grid.Height - 1),
            _ => throw new ArgumentOutOfRangeException(nameof(side), side, "Door side must be cardinal."),
        };
    }
}

[Fmt("{rooms:\n\n\n}")]
public sealed record Input(List<Room> Rooms)
{
    /// <summary>
    /// West-to-east length of room <c>T</c>.
    /// The first pass treats each printed cell as a mundane maze;
    /// each further pass nests rooms inside rooms. Part 1 asks for
    /// <paramref name="expansions"/> nestings on top of that first pass.
    /// </summary>
    public long? WestEast(int expansions)
    {
        var tables = new Dictionary<char, ExitDistances>(Rooms.Count);
        foreach (var room in Rooms)
            tables[room.Name] = room.ExitDistances();

        for (var level = 0; level < expansions + 1; level++)
        {
            var next = new Dictionary<char, ExitDistances>(Rooms.Count);
            foreach (var room in Rooms)
                next[room.Name] = room.Exits(tables);
            tables = next;
        }

        return tables.TryGetValue('T', out var top) &&
               top.TryGetValue(SidePair.Of(Dir.W, Dir.E), out var dist)
            ? dist
            : null;
    }
}

public sealed class Day12() : DayOf2026<Input>(12, "Unfathomable Workshop")
{
    private const int Expansions = 8;

    public override Input Parse(string input) => input.Parse<Input>();

    public override Answer? Part1(Input data) =>
        data.WestEast(Expansions)
        ?? throw new InvalidOperationException("Room T has no west-east route.");

    public override Answer? Part2(Input data) => null;

    public override IReadOnlyList<SampleTest> Tests =>
    [
        new(
            "Sample",
            """
            Room "T":

            92tt9
            2929t
            TTt2T
            ttt29
            99t9t

            ##.##
            ##..#
            ..#..
            #...#
            ##.##


            Room "t":

            t9tt9
            9t2tt
            t9t9t
            tt22t
            9tt29

            ##.##
            ##..#
            ..#..
            #..##
            ##.##


            Room "9":

            92229
            ttt9t
            t2ttt
            t9t29
            9tt9t

            ##.##
            ###.#
            ..#..
            #.###
            ##.##


            Room "2":

            92299
            222t2
            222t2
            9t222
            29229

            ##.##
            #..##
            ..#..
            ##..#
            ##.##
            """,
            ExpectedPart1: 19472200L),
    ];

    public override ExpectedResult Expected => new(999931864271214L, Expect.Unknown);

    /// <summary>IDE gutter ▶ — full day report (samples + real).</summary>
    public static void Main() => DayRunner.RunAndPrintDay(new Day12());
}

// Year 2026 Day 12 : Unfathomable Workshop
// === TEST: Sample ===
//  [V] Part 1: 19472200
//  [?] Part 2: unsolved
// === Running on Real Data ===
// Year 2026 Day 12 : Unfathomable Workshop
//      Load  : [   3ms |   198KB ]
//      Parse : [  <1ms |   504KB ]
//  [V] Part 1: [ 596ms |  2.96MB ] -> 999931864271214
//  [?] Part 2: [  <1ms |    16KB ] -> unsolved
