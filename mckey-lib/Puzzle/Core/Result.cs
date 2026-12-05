using McKeyLib.Puzzle.Util;

namespace McKeyLib.Puzzle;

/// <summary>
/// Expected real-input answers. Use <see cref="Expect.Unknown"/> (or omit) when not known yet.
/// <code>
/// new(1151792, 21790168)
/// new(1151792, Expect.Unknown)   // part2 not known
/// ExpectedResult.None            // both unknown
/// </code>
/// </summary>
public sealed record ExpectedResult(Expect Part1 = default, Expect Part2 = default)
{
    public static ExpectedResult None { get; } = new();
}

/// <summary>
/// Sample input. Omit or pass <see cref="Expect.Unknown"/> for a part that is not checked yet.
/// <code>
/// new("Sample", input, 11, 31)
/// new("Sample", input, 11)                    // part2 unknown
/// new("Sample", input, ExpectedPart1: 11)     // named
/// </code>
/// </summary>
public sealed record SampleTest(
    string Name,
    string Input,
    Expect ExpectedPart1 = default,
    Expect ExpectedPart2 = default);

public sealed record PartResult(
    int Part,
    Answer? Result,
    Expect Expected,
    Status Status,
    SolError? Error,
    long TimeMs,
    double MemoryMb);

public sealed record TestRunResult(
    SampleTest Test,
    PartResult Part1,
    PartResult Part2);

public sealed record RunResult(
    Day Day,
    IReadOnlyList<TestRunResult> TestResults,
    IReadOnlyList<PartResult> RealResults,
    Measurement LoadMeasurement,
    Measurement ParseMeasurement = default,
    string? LoadError = null,
    string? ParseError = null);
