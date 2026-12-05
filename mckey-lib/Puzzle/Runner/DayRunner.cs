using McKeyLib.Puzzle.Loader;
using McKeyLib.Puzzle.Output;
using McKeyLib.Puzzle.Util;

namespace McKeyLib.Puzzle.Runner;

/// <summary>Runs a single day: samples + real input (parse once per input, then both parts).</summary>
public sealed class DayRunner
{
    private readonly FileLoader _loader;
    private readonly TimeSpan _timeout;

    public DayRunner(FileLoader? loader = null, TimeSpan? timeout = null)
    {
        _loader = loader ?? new FileLoader();
        _timeout = timeout ?? TimeSpan.FromSeconds(30);
    }

    public static DayRunner Default { get; } = new();

    public RunResult Run(Day day) => RunCore(day, runSamples: true);

    public RunResult RunRealOnly(Day day) => RunCore(day, runSamples: false);

    public RunResult RunAndPrint(Day day)
    {
        var result = Run(day);
        OutputFormatter.PrintDayResult(result);
        return result;
    }

    public static RunResult RunAndPrintDay(Day day) => Default.RunAndPrint(day);


    private RunResult RunCore(Day day, bool runSamples)
    {
        var testResults = runSamples
            ? day.Tests.Select(t => RunTest(day, t)).ToList()
            : new List<TestRunResult>();

        Measurement loadMeasurement;
        string? loadError = null;
        string? input = null;

        try
        {
            (input, loadMeasurement) = Measure.Run(() => _loader.LoadInput(day.Year, day.DayNumber));
        }
        catch (Exception ex)
        {
            loadMeasurement = default;
            loadError = ex.Message;
        }

        if (input is null)
        {
            var err = new SolError.RuntimeError(new FileNotFoundException(loadError ?? "input load failed"));
            return new RunResult(
                day,
                testResults,
                [FailedPart(1, Expect.Unknown, err), FailedPart(2, Expect.Unknown, err)],
                loadMeasurement,
                LoadError: loadError);
        }

        var (data, parseMeasurement, parseError) = RunParse(day, input);
        if (parseError is not null)
        {
            return new RunResult(
                day,
                testResults,
                [
                    FailedPart(1, day.Expected.Part1, parseError),
                    FailedPart(2, day.Expected.Part2, parseError),
                ],
                loadMeasurement,
                parseMeasurement,
                LoadError: null,
                ParseError: ErrorText(parseError));
        }

        // data may be null only for reference-type TParsed that deliberately returns null
        var realResults = new[]
        {
            RunPart(() => day.Part1Boxed(data), 1, day.Expected.Part1),
            RunPart(() => day.Part2Boxed(data), 2, day.Expected.Part2),
        };

        return new RunResult(day, testResults, realResults, loadMeasurement, parseMeasurement);
    }

    private TestRunResult RunTest(Day day, SampleTest test)
    {
        var (data, _, parseError) = RunParse(day, test.Input);
        if (parseError is not null)
        {
            return new TestRunResult(
                test,
                FailedPart(1, test.ExpectedPart1, parseError),
                FailedPart(2, test.ExpectedPart2, parseError));
        }

        var part1 = RunPart(() => day.Part1Boxed(data), 1, test.ExpectedPart1);
        var part2 = RunPart(() => day.Part2Boxed(data), 2, test.ExpectedPart2);
        return new TestRunResult(test, part1, part2);
    }

    private (object? Data, Measurement Measurement, SolError? Error) RunParse(Day day, string input)
    {
        try
        {
            using var cts = new CancellationTokenSource(_timeout);
            var task = Task.Run(
                () => Measure.Run(() => day.ParseBoxed(input)),
                cts.Token);

            if (!task.Wait(_timeout))
            {
                return (null, new Measurement((long)_timeout.TotalMilliseconds, 0),
                    new SolError.Timeout((long)_timeout.TotalMilliseconds));
            }

            var (data, measurement) = task.Result;
            return (data, measurement, null);
        }
        catch (AggregateException ae) when (ae.InnerException is not null)
        {
            return (null, default, new SolError.RuntimeError(ae.InnerException));
        }
        catch (Exception ex)
        {
            return (null, default, new SolError.RuntimeError(ex));
        }
    }

    private PartResult RunPart(Func<Answer?> action, int part, Expect expected)
    {
        try
        {
            using var cts = new CancellationTokenSource(_timeout);
            var task = Task.Run(() => Measure.Run(action), cts.Token);

            if (!task.Wait(_timeout))
            {
                return new PartResult(
                    part,
                    Result: null,
                    Expected: expected,
                    Status: Status.Error,
                    Error: new SolError.Timeout((long)_timeout.TotalMilliseconds),
                    TimeMs: (long)_timeout.TotalMilliseconds,
                    MemoryMb: 0);
            }

            var (result, measurement) = task.Result;
            return new PartResult(
                part,
                result,
                expected,
                ResolveStatus(result, expected),
                null,
                measurement.TimeMs,
                measurement.MemoryMb);
        }
        catch (AggregateException ae) when (ae.InnerException is not null)
        {
            return ErrorPart(part, expected, ae.InnerException);
        }
        catch (Exception ex)
        {
            return ErrorPart(part, expected, ex);
        }
    }

    internal static Status ResolveStatus(Answer? result, Expect expected)
    {
        if (result is null)
            return Status.Unsolved;
        if (!expected.IsKnown)
            return Status.Verified;
        return result.Value.Equals(expected.Value) ? Status.Verified : Status.Failed;
    }

    private static PartResult ErrorPart(int part, Expect expected, Exception ex) =>
        new(part, null, expected, Status.Error, new SolError.RuntimeError(ex), 0, 0);

    private static PartResult FailedPart(int part, Expect expected, SolError error) =>
        new(part, null, expected, Status.Error, error, 0, 0);

    private static string ErrorText(SolError error) => error switch
    {
        SolError.Timeout t => $"Timeout after {t.Ms}ms",
        SolError.RuntimeError r => r.Exception.Message,
        _ => "Unknown error",
    };
}
