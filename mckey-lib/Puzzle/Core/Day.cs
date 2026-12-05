namespace McKeyLib.Puzzle;

/// <summary>
/// Type-erased day solution (registry / runner). Prefer <see cref="Day{TParsed}"/>.
/// </summary>
public abstract class Day(int year, int day, string title, string? alt = null)
{
    public int Year { get; } = year;
    public int DayNumber { get; } = day;
    public string Title { get; } = title;

    /// <summary>Optional label for alternative solutions (e.g. "alt", "dp").</summary>
    public string? Alt { get; } = alt;

    /// <summary>Expected real-input answers (<see cref="Expect.Unknown"/> = not checked).</summary>
    public virtual ExpectedResult Expected => ExpectedResult.None;

    /// <summary>Sample tests (<see cref="Expect.Unknown"/> on a part = skip check).</summary>
    public virtual IReadOnlyList<SampleTest> Tests => Array.Empty<SampleTest>();

    public string Label =>
        Alt is null
            ? $"{Year}/day{DayNumber:D2}"
            : $"{Year}/day{DayNumber:D2}({Alt})";

    /// <summary>Parse input once (boxed for the type-erased runner).</summary>
    protected internal abstract object? ParseBoxed(string input);

    /// <summary>Part 1 from parsed data (boxed).</summary>
    protected internal abstract Answer? Part1Boxed(object? data);

    /// <summary>Part 2 from parsed data (boxed).</summary>
    protected internal abstract Answer? Part2Boxed(object? data);
}

/// <summary>
/// Day solution with a single parse shared by both parts.
/// <code>
/// public sealed class Day01() : DayOf2024&lt;Day01.Data&gt;(1, "Title")
/// {
///     public override Data Parse(string input) => ...;
///     public override Answer? Part1(Data data) => ...;
///     public override Answer? Part2(Data data) => null;
///
///     // IDE gutter ▶ (entry point for this day only):
///     public static void Main() => DayRunner.RunAndPrintDay(new Day01());
/// }
/// </code>
/// </summary>
public abstract class Day<TParsed>(int year, int day, string title, string? alt = null)
    : Day(year, day, title, alt)
{
    public abstract TParsed Parse(string input);

    public abstract Answer? Part1(TParsed data);

    public abstract Answer? Part2(TParsed data);

    protected internal sealed override object? ParseBoxed(string input) => Parse(input);

    protected internal sealed override Answer? Part1Boxed(object? data) =>
        Part1(Unbox(data));

    protected internal sealed override Answer? Part2Boxed(object? data) =>
        Part2(Unbox(data));

    private static TParsed Unbox(object? data)
    {
        if (data is TParsed parsed)
            return parsed;

        if (data is null)
        {
            if (default(TParsed) is null)
                return default!;
            throw new InvalidOperationException(
                $"Parse returned null but {typeof(TParsed).Name} is a non-nullable value type.");
        }

        throw new InvalidCastException(
            $"Parsed data is {data.GetType().Name}, expected {typeof(TParsed).Name}.");
    }
}
