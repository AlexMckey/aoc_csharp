using McKeyLib.AocParse;
using McKeyLib.Geometry;
using McKeyLib.Grid;
using McKeyLib.Puzzle;
using McKeyLib.Puzzle.Runner;
using McKeyLib.Traverse;

namespace AocApp.Year2026.Day10;

using Data = List<Grid<char>>;

public sealed class Day10() : DayOf2026<Data>(10, "Icy Expanse")
{
    public override Data Parse(string input) =>
        input.Replace("\r\n", "\n").Replace('\r', '\n').Parse<Data>();

    public override Answer? Part1(Data regions) => Product(regions, EachDist);

    public override Answer? Part2(Data regions) => Product(regions, SynchroDist);

    public override IReadOnlyList<SampleTest> Tests =>
    [
        new(
            "Test1",
            """
            ###################
            #@#...#@....#@....#
            #.#.#.#.###.#.#####
            #...#.#.#.#.#.#...#
            #.#####.#.#.#.#.#.#
            #....S#...#S#...#S#
            ###################

            #########################
            #@..#.#@....#@..#.#@....#
            #.###.#.#####.#.#.#####.#
            #.....#.#...#.#.#.#.#...#
            #####.#.#.###.###.#.#.###
            #....S#....S#....S#....S#
            #########################

            #########################
            #@..#...#@....#.#@......#
            #.#.#.#.#.#####.#.#.#####
            #.#...#.#.#.....#.#.....#
            #.#######.#.###.#.#####.#
            #...#...#.#...#.#.#...#.#
            #.#.#.###.###.#.#.###.#.#
            #.#....S#.....#S#...#..S#
            #########################
            """,
            ExpectedPart1: 48384L,
            ExpectedPart2: 11424L),
    ];

    public override ExpectedResult Expected => new(48467607552L, 1118870972L);

    /// <summary>IDE gutter ▶ — full day report (samples + real).</summary>
    public static void Main() => DayRunner.RunAndPrintDay(new Day10());

    private static long Product(Data regions, Func<Grid<char>, long> distance)
    {
        var product = 1L;
        foreach (var region in regions)
            product *= distance(region);
        return product;
    }

    private static Neighbors<Pos> Open(Grid<char> grid) =>
        p => grid.Near(p, Dirs.Axis, static (_, cell) => cell != '#');

    private static long EachDist(Grid<char> grid)
    {
        var near = Open(grid);
        var sum = 0L;
        foreach (var robot in grid.FindAll('@'))
        {
            var path = Bfs.Search(robot, near, p => grid[p] == 'S');
            if (!path.Found)
                throw new InvalidOperationException($"no shelter from {robot}");
            sum += path.Dist[path.Goal];
        }

        return sum;
    }

    private static long SynchroDist(Grid<char> grid)
    {
        var distToShelter = Bfs.SearchMulti(grid.FindAll('S'), Open(grid)).Dist;
        var start = new Robots(grid.FindAll('@').ToArray());

        NeighborsWithCost<Robots> near = state =>
        {
            var moves = new List<(Robots Neighbor, long Cost)>(Dirs.Axis.Length);
            foreach (var dir in Dirs.Axis)
            {
                var next = new Pos[state.Count];
                for (var i = 0; i < state.Count; i++)
                {
                    var ahead = state[i] + dir;
                    next[i] = grid.TryGet(ahead, out var cell) && cell != '#' ? ahead : state[i];
                }

                moves.Add((new Robots(next), 1));
            }

            return moves;
        };

        var path = AStar.Search(
            start,
            near,
            state =>
            {
                var worst = 0L;
                for (var i = 0; i < state.Count; i++)
                    worst = Math.Max(worst, distToShelter[state[i]]);
                return worst;
            },
            state =>
            {
                for (var i = 0; i < state.Count; i++)
                {
                    if (distToShelter[state[i]] != 0)
                        return false;
                }

                return true;
            });

        if (!path.Found)
            throw new InvalidOperationException("no synchronized path");
        return path.Dist[path.Goal];
    }

    /// <summary>Robot positions in row order. Equality is by position, not by the array object.</summary>
    private readonly struct Robots(Pos[] at) : IEquatable<Robots>
    {
        public int Count => at.Length;

        public Pos this[int i] => at[i];

        public bool Equals(Robots other)
        {
            if (at.Length != other.Count)
                return false;
            for (var i = 0; i < at.Length; i++)
            {
                if (at[i] != other[i])
                    return false;
            }

            return true;
        }

        public override bool Equals(object? obj) => obj is Robots other && Equals(other);

        public override int GetHashCode()
        {
            var hash = new HashCode();
            foreach (var p in at)
                hash.Add(p);
            return hash.ToHashCode();
        }
    }
}

//Year 2026 Day 10 : Icy Expanse
// === TEST: Test1 ===
//     [V] Part 1: 48384
//     [V] Part 2: 11424
// === Running on Real Data ===
// Year 2026 Day 10 : Icy Expanse
//     Load  : [   1ms |    69KB ]
//     Parse : [  <1ms |   107KB ]
// [V] Part 1: [   2ms |   732KB ] -> 48467607552
// [V] Part 2: [ 979ms | 17.81MB ] -> 1118870972
