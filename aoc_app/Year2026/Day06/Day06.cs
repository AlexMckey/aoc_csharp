using McKeyLib.AocParse;
using McKeyLib.Geometry;
using McKeyLib.Puzzle;
using McKeyLib.Puzzle.Runner;
using McKeyLib.Traverse;

namespace AocApp.Year2026.Day06;

using LightId = int;

[Fmt("{from}-{to:comma}")]
public sealed record Wires(LightId From, HashSet<LightId> To)
{
    public IEnumerable<(LightId From, LightId To)> Connections() =>
        To.SelectMany(to => new[] { (From, to), (to, From) });
}

public sealed record Data(List<Wires> Wires, Dictionary<LightId, Pos> Anchors, LightId Target);

public sealed class Day06() : DayOf2026<Data>(6, "Obscured Airfield")
{
    private static readonly Dictionary<LightId, Pos> RealAnchors = new()
    {
        [1] = new Pos(47, 30),
        [2] = new Pos(29, 59),
        [3] = new Pos(56, 35),
    };

    private const LightId RealTarget = 2026;

    public override Data Parse(string input)
    {
        input = input.Replace("\r\n", "\n").Replace('\r', '\n');
        var parts = input.Split("\n\n", 2, StringSplitOptions.None);
        var wires = parts[0].Parse<List<Wires>>();
        if (parts.Length == 1)
            return new Data(wires, RealAnchors, RealTarget);

        var lines = parts[1].Split('\n');
        var anchors = new Dictionary<LightId, Pos>();
        foreach (var line in lines[..^1])
        {
            var bits = line.Split(' ');
            anchors[int.Parse(bits[0])] = Pos.Parse(bits[1]);
        }

        return new Data(wires, anchors, int.Parse(lines[^1]));
    }

    public override Answer? Part1(Data input)
    {
        var g = GraphOf(input.Wires);
        return Bfs.SearchMulti(g.Corners, g.Near).Dist.MaxBy(kv => kv.Value).Key;
    }

    public override Answer? Part2(Data input)
    {
        var at = Locate(input.Wires, input.Anchors, input.Target);
        if (at is null)
            return null;
        return new Answer(at);
    }

    public override IReadOnlyList<SampleTest> Tests =>
    [
        new(
            "Test1",
            """
            7-8
            6-9,8
            1-4,6
            5-7,6,2
            9-2,4
            3-1
            8-3

            1 11,20
            2 10,22
            3 12,20
            7
            """,
            ExpectedPart1: 6,
            ExpectedPart2: "12,22"),
    ];

    public override ExpectedResult Expected => new(1079, "31,40");

    /// <summary>IDE gutter ▶ — full day report (samples + real).</summary>
    public static void Main() => DayRunner.RunAndPrintDay(new Day06());

    private sealed class Graph(Dictionary<LightId, List<LightId>> adj)
    {
        public IEnumerable<LightId> Near(LightId id) =>
            adj.TryGetValue(id, out var next) ? next : [];

        public IEnumerable<LightId> Corners =>
            adj.Where(kv => kv.Value.Count == 2).Select(kv => kv.Key);
    }

    private static Graph GraphOf(List<Wires> wires)
    {
        var adj = new Dictionary<LightId, List<LightId>>();
        foreach (var (from, to) in wires.SelectMany(w => w.Connections()))
        {
            if (!adj.TryGetValue(from, out var next))
                adj[from] = next = [];
            next.Add(to);
        }

        return new Graph(adj);
    }

    private static string? Locate(
        List<Wires> wires,
        Dictionary<LightId, Pos> anchors,
        LightId target)
    {
        var g = GraphOf(wires);
        var corners = g.Corners.ToList();
        var c1 = corners[0];
        var dist1 = Bfs.Search(c1, g.Near).Dist;
        var c2 = corners.Where(c => c != c1).MinBy(c => dist1[c]);
        var dist2 = Bfs.Search(c2, g.Near).Dist;
        var side = dist2.Values.Max() / 2;

        var grid = new Dictionary<LightId, Pos>(dist1.Count);
        foreach (var (id, d) in dist1)
        {
            var x = (d - dist2[id] + side) / 2;
            grid[id] = new Pos((int)x, (int)(d - x));
        }

        var pivot = anchors.Keys.First();
        var origin = anchors[pivot];
        var local = grid[pivot];
        var transform = Transforms.FirstOrDefault(t =>
            anchors.Where(kv => kv.Key != pivot)
                .All(kv => origin + t(grid[kv.Key] - local) == kv.Value));
        if (transform is null)
            return null;

        var p = origin + transform(grid[target] - local);
        return $"{p.X},{p.Y}";
    }

    private static readonly Func<Pos, Pos>[] Transforms =
    [
        static p => p.RotL(0),
        static p => p.RotL(1),
        static p => p.RotL(2),
        static p => p.RotL(3),
        static p => FlipX(p).RotL(0),
        static p => FlipX(p).RotL(1),
        static p => FlipX(p).RotL(2),
        static p => FlipX(p).RotL(3),
    ];

    private static Pos FlipX(Pos p) => new(-p.X, p.Y);
}

// Year 2026 Day 06 : Obscured Airfield
// === TEST: Test1 ===
// [V] Part 1: 6
// [V] Part 2: 12,22
// === Running on Real Data ===
// Year 2026 Day 06 : Obscured Airfield
//     Load  : [   2ms |   155KB ]
//     Parse : [   4ms |  3.03MB ]
// [V] Part 1: [   2ms |   946KB ] -> 1079
// [V] Part 2: [   2ms |  1.20MB ] -> 31,40
