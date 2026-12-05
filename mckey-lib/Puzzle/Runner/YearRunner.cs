using McKeyLib.Puzzle.Output;

namespace McKeyLib.Puzzle.Runner;

/// <summary>Runs all days of a year and prints the summary table.</summary>
public static class YearRunner
{
    /// <summary>
    /// Runs real-input solves for each day (in parallel) and prints the year summary.
    /// </summary>
    public static IReadOnlyList<RunResult> Run(int year, IReadOnlyList<Day> days, DayRunner? runner = null)
    {
        runner ??= DayRunner.Default;

        var results = new RunResult[days.Count];
        Parallel.For(0, days.Count, i =>
        {
            results[i] = runner.RunRealOnly(days[i]);
        });

        // Keep registration order (not race order)
        var ordered = results.ToList();
        OutputFormatter.PrintYearSummary(year, ordered);
        return ordered;
    }
}
