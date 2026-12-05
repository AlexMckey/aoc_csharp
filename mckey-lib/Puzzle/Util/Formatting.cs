using System.Globalization;

namespace McKeyLib.Puzzle.Util;

/// <summary>Plain time/memory formatting helpers for reports.</summary>
public static class Formatting
{
    public static string FormatTime(long ms) => ms switch
    {
        < 1 => "<1ms",
        < 1000 => $"{ms}ms",
        < 60_000 => string.Format(CultureInfo.InvariantCulture, "{0:0.00}s", ms / 1000.0),
        _ => string.Format(CultureInfo.InvariantCulture, "{0:0.00}m", ms / 60_000.0),
    };

    public static string FormatMemory(double mb) => mb switch
    {
        < 1 => string.Format(CultureInfo.InvariantCulture, "{0:0}KB", mb * 1024),
        < 1024 => string.Format(CultureInfo.InvariantCulture, "{0:0.00}MB", mb),
        _ => string.Format(CultureInfo.InvariantCulture, "{0:0.00}GB", mb / 1024.0),
    };

    // Three bands. Previous 4-band set (<10ms / <1MB green) painted almost every
    // AoC part green. These cut at typical parse vs non-trivial work.

    /// <summary>Spectre markup color name for time thresholds.</summary>
    public static string TimeColor(long ms) => ms switch
    {
        < 5 => "green",
        < 30 => "yellow",
        _ => "red",
    };

    /// <summary>Spectre markup color name for memory thresholds (heap delta MB).</summary>
    public static string MemoryColor(double mb) => mb switch
    {
        < 0.5 => "green",
        < 4 => "yellow",
        _ => "red",
    };
}
