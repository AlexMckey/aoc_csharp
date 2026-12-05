using System.Text.RegularExpressions;

namespace McKeyLib.Parse;

public static partial class P
{
    private static readonly Regex BlockSep = new(@"(?:\r?\n){2}", RegexOptions.Compiled);
    private static readonly Regex Num = new(@"-?\d+", RegexOptions.Compiled);

    /// <summary>Every physical line (empty lines significant).</summary>
    public static Parser<IReadOnlyList<T>> Lines<T>(Parser<T> p) => s =>
    {
        var lines = SplitLines(s);
        var items = lines.Select((line, i) => (line, i)).ToList();
        return ParserOps.TraverseIndexed(items, i => $"Line[{i}]", p);
    };

    /// <summary>Non-empty physical lines; paths keep original line indices.</summary>
    public static Parser<IReadOnlyList<T>> NonEmptyLines<T>(Parser<T> p) => s =>
    {
        var lines = SplitLines(s);
        var items = lines
            .Select((line, i) => (line, i))
            .Where(t => t.line.Length > 0)
            .ToList();
        return ParserOps.TraverseIndexed(items, i => $"Line[{i}]", p);
    };

    /// <summary>
    /// Homogeneous blank-line blocks: every block parsed with the same <paramref name="p"/>.
    /// Analogous to A+ <c>string.Blocks()</c>.
    /// </summary>
    public static Parser<IReadOnlyList<T>> Blocks<T>(Parser<T> p) => s =>
    {
        var blocks = NonEmptyBlocks(s);
        var items = blocks.Select((b, i) => (b, i)).ToList();
        return ParserOps.TraverseIndexed(items, i => $"Block[{i}]", p);
    };

    /// <summary>
    /// Fixed-arity product of blank-line blocks (heterogeneous).
    /// Block count must match parser arity (no extras).
    /// </summary>
    public static Parser<(T1, T2)> Blocks<T1, T2>(Parser<T1> p1, Parser<T2> p2) => s =>
    {
        var blocks = NonEmptyBlocks(s);
        if (blocks.Count != 2)
            return Parsed<(T1, T2)>.Fail($"Expected 2 blocks, got {blocks.Count}");

        return ApplyBlock(blocks[0], 0, p1).FlatMap(a =>
            ApplyBlock(blocks[1], 1, p2).Map(b => (a, b)));
    };

    /// <inheritdoc cref="Blocks{T1,T2}"/>
    public static Parser<(T1, T2, T3)> Blocks<T1, T2, T3>(
        Parser<T1> p1,
        Parser<T2> p2,
        Parser<T3> p3) => s =>
    {
        var blocks = NonEmptyBlocks(s);
        if (blocks.Count != 3)
            return Parsed<(T1, T2, T3)>.Fail($"Expected 3 blocks, got {blocks.Count}");

        return ApplyBlock(blocks[0], 0, p1).FlatMap(a =>
            ApplyBlock(blocks[1], 1, p2).FlatMap(b =>
                ApplyBlock(blocks[2], 2, p3).Map(c => (a, b, c))));
    };

    /// <summary>
    /// All blank-line blocks except the last → <paramref name="body"/>;
    /// last block → <paramref name="last"/>. Requires at least one block.
    /// </summary>
    public static Parser<(IReadOnlyList<TBody> Body, TLast Last)> LeadingBlocks<TBody, TLast>(
        Parser<TBody> body,
        Parser<TLast> last) => s =>
    {
        var blocks = NonEmptyBlocks(s);
        if (blocks.Count == 0)
            return Parsed<(IReadOnlyList<TBody>, TLast)>.Fail("Expected at least 1 block");

        var bodyItems = blocks
            .Take(blocks.Count - 1)
            .Select((b, i) => (b, i))
            .ToList();
        var bodyParsed = ParserOps.TraverseIndexed(bodyItems, i => $"Block[{i}]", body);
        return bodyParsed.FlatMap(bodies =>
            ApplyBlock(blocks[^1], blocks.Count - 1, last)
                .Map(tail => ((IReadOnlyList<TBody>)bodies, tail)));
    };

    /// <summary>
    /// Split by <paramref name="delim"/> (regex) and parse each token with <paramref name="p"/>.
    /// Empty tokens dropped unless <paramref name="keepEmpty"/>.
    /// </summary>
    public static Parser<IReadOnlyList<T>> SplitSeq<T>(
        string delim,
        Parser<T> p,
        bool keepEmpty = false) => s =>
    {
        var parts = Regex.Split(s, delim);
        if (!keepEmpty)
            parts = parts.Where(t => t.Length > 0).ToArray();
        var items = parts.Select((t, i) => (t, i)).ToList();
        return ParserOps.TraverseIndexed(items, i => $"Split[{i}]", p);
    };

    /// <summary>Every regex match string, parsed with <paramref name="p"/>.</summary>
    public static Parser<IReadOnlyList<T>> MatchedSeq<T>(Regex regex, Parser<T> p) => s =>
    {
        var items = regex.Matches(s)
            .Select(m => m.Value)
            .Select((t, i) => (t, i))
            .ToList();
        return ParserOps.TraverseIndexed(items, i => $"Match[{i}]", p);
    };

    public static Parser<IReadOnlyList<T>> MatchedSeq<T>(string regex, Parser<T> p) =>
        MatchedSeq(new Regex(regex, RegexOptions.Compiled), p);

    /// <summary>Extract every signed integer from noisy text.</summary>
    public static Parser<IReadOnlyList<int>> Ints { get; } = MatchedSeq(Num, Int);

    /// <summary>Extract every signed long from noisy text.</summary>
    public static Parser<IReadOnlyList<long>> Longs { get; } = MatchedSeq(Num, Long);

    private static string[] SplitLines(string s)
    {
        // Preserve empty trailing line behavior similar to Kotlin lines()
        return s.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
    }

    private static IReadOnlyList<string> NonEmptyBlocks(string s) =>
        BlockSep.Split(s).Where(b => b.Length > 0).ToList();

    private static Parsed<T> ApplyBlock<T>(string fragment, int index, Parser<T> p) =>
        p(fragment) switch
        {
            Parsed<T>.Ok ok => Parsed<T>.Success(ok.Value),
            Parsed<T>.Err err => Parsed<T>.Fail(err.Error.Prepend($"Block[{index}]")),
            _ => throw new InvalidOperationException(),
        };
}
