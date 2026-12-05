namespace McKeyLib.Puzzle.Util;

public readonly record struct Measurement(long TimeMs, double MemoryMb);

public static class Measure
{
    /// <summary>
    /// Runs <paramref name="block"/> and returns its result with wall time and approx. GC heap delta.
    /// </summary>
    public static (T Result, Measurement Measurement) Run<T>(Func<T> block)
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        var startMemory = GC.GetTotalMemory(forceFullCollection: false);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var result = block();
        sw.Stop();
        var endMemory = GC.GetTotalMemory(forceFullCollection: false);

        var timeMs = sw.ElapsedMilliseconds;
        var memoryMb = Math.Max(0.0, (endMemory - startMemory) / (1024.0 * 1024.0));
        return (result, new Measurement(timeMs, memoryMb));
    }

    public static Measurement Run(Action block)
    {
        var (_, m) = Run<object?>(() =>
        {
            block();
            return null;
        });
        return m;
    }
}
