using McKeyLib.Geometry;
using McKeyLib.Grid;
using McKeyLib.Puzzle;
using McKeyLib.Puzzle.Runner;

namespace AocApp.Year2026.Day03;

using Data = MapGrid<char>;

public sealed class Day03() : DayOf2026<Data>(3, "Foggy Forest")
{
    public override Data Parse(string input) => CharMapGrid.ParseSkip(input, ch => ch == '.');

    private bool IsSquare(Data grid, Pos p1, Pos p2)
    {
        var d = p2 - p1;
        var p3 =  p2 + d.RotR();
        var p4 =  p1 + d.RotR();
        return grid.Contains(p3) && grid.Contains(p4); 
    }

    private int Part(Data grid, bool checkRotated = false)
    {
        var ps = grid.FindAll(ch => ch ==  '#');
        var posEnumerable = ps.ToList();
        return posEnumerable.Where(p => p.X != grid.Bounds.Dims.X && p.Y != grid.Bounds.Dims.Y)
            .Sum(p1 =>
                posEnumerable.Count(p2 =>
                    (checkRotated ? p2.Y >= p1.Y : p2.Y == p1.Y) &&
                    p2.X > p1.X &&
                    IsSquare(grid, p1, p2))
            );
    }
        
    public override Answer? Part1(Data data) => Part(data, false);

    public override Answer? Part2(Data data) => Part(data, true);
    
    public override IReadOnlyList<SampleTest> Tests =>
    [
        new("Test1", ".#..#\n.....\n.....\n.#..#\n.....", ExpectedPart1: 1),
        new("Test2", "#.###\n.##.#\n##.##\n.#.#.\n.##.#", ExpectedPart1: 1, ExpectedPart2: 5),
        new("Test3", "#...#\n.....\n..#.#\n.....\n#.#.#", ExpectedPart1: 2),
        new("Test4", ".##..\n.##.#\n.....\n#.##.\n..##.", ExpectedPart1: 2),
        new("Test5", "#.#.#\n.....\n#.#.#\n.....\n#.#.#", ExpectedPart1: 5, ExpectedPart2: 6),
        new("Test6", "#####\n#####\n#####\n#####\n#####", ExpectedPart1: 30),
        new("Test7", ".#...\n....#\n.....\n#....\n...#.", ExpectedPart2: 1),
        new("Test8", "....#..\n.......\n#......\n.......\n......#\n.......\n..#....", ExpectedPart2: 1), 
        new("Test9", "#######\n#######\n#######\n#######\n#######\n#######\n#######", ExpectedPart2: 196),
    ];
    
    public override ExpectedResult Expected => new(400, 2228);
    
    /// <summary>IDE gutter ▶ — full day report (samples + real).</summary>
    public static void Main() => DayRunner.RunAndPrintDay(new Day03());
}

// Year 2026 Day 03 : Foggy Forest
// === TEST: Test1 ===
// [V] Part 1: 1
// [V] Part 2: 1
// === TEST: Test2 ===
// [V] Part 1: 1
// [V] Part 2: 5
// === TEST: Test3 ===
// [V] Part 1: 2
// [V] Part 2: 2
// === TEST: Test4 ===
// [V] Part 1: 2
// [V] Part 2: 3
// === TEST: Test5 ===
// [V] Part 1: 5
// [V] Part 2: 6
// === TEST: Test6 ===
// [V] Part 1: 30
// [V] Part 2: 50
// === TEST: Test7 ===
// [V] Part 1: 0
// [V] Part 2: 1
// === TEST: Test8 ===
// [V] Part 1: 0
// [V] Part 2: 1
// === TEST: Test9 ===
// [V] Part 1: 91
// [V] Part 2: 196
// === Running on Real Data ===
// Year 2026 Day 03 : Foggy Forest
//     Load  : [   1ms |   152KB ]
//     Parse : [  <1ms |   184KB ]
// [V] Part 1: [  44ms |   181KB ] -> 400
// [V] Part 2: [ 126ms |   176KB ] -> 2228


