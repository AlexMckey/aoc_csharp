using System.Text.RegularExpressions;

namespace McKeyLib.Parse;

public static partial class P
{
    // --- Splits (2..6 fields) → value-tuple ---

    public static Parser<(TA, TB)> Splits<TA, TB>(
        string delim,
        Parser<TA> pa,
        Parser<TB> pb,
        IReadOnlyList<string>? labels = null) =>
        SplitMap(delim, pa, pb, static (a, b) => (a, b), labels);

    public static Parser<(TA, TB, TC)> Splits<TA, TB, TC>(
        string delim,
        Parser<TA> pa,
        Parser<TB> pb,
        Parser<TC> pc,
        IReadOnlyList<string>? labels = null) =>
        SplitMap(delim, pa, pb, pc, static (a, b, c) => (a, b, c), labels);

    public static Parser<(TA, TB, TC, TD)> Splits<TA, TB, TC, TD>(
        string delim,
        Parser<TA> pa,
        Parser<TB> pb,
        Parser<TC> pc,
        Parser<TD> pd,
        IReadOnlyList<string>? labels = null) =>
        SplitMap(delim, pa, pb, pc, pd, static (a, b, c, d) => (a, b, c, d), labels);

    public static Parser<(TA, TB, TC, TD, TE)> Splits<TA, TB, TC, TD, TE>(
        string delim,
        Parser<TA> pa,
        Parser<TB> pb,
        Parser<TC> pc,
        Parser<TD> pd,
        Parser<TE> pe,
        IReadOnlyList<string>? labels = null) =>
        SplitMap(delim, pa, pb, pc, pd, pe, static (a, b, c, d, e) => (a, b, c, d, e), labels);

    public static Parser<(TA, TB, TC, TD, TE, TF)> Splits<TA, TB, TC, TD, TE, TF>(
        string delim,
        Parser<TA> pa,
        Parser<TB> pb,
        Parser<TC> pc,
        Parser<TD> pd,
        Parser<TE> pe,
        Parser<TF> pf,
        IReadOnlyList<string>? labels = null) =>
        SplitMap(delim, pa, pb, pc, pd, pe, pf, static (a, b, c, d, e, f) => (a, b, c, d, e, f), labels);

    // --- SplitMap: split + build ---

    public static Parser<TResult> SplitMap<TA, TB, TResult>(
        string delim,
        Parser<TA> pa,
        Parser<TB> pb,
        Func<TA, TB, TResult> build,
        IReadOnlyList<string>? labels = null) =>
        SplitMapImpl(delim, [pa.Box(), pb.Box()], labels ?? ["_1", "_2"],
            v => build((TA)v[0]!, (TB)v[1]!));

    public static Parser<TResult> SplitMap<TA, TB, TC, TResult>(
        string delim,
        Parser<TA> pa,
        Parser<TB> pb,
        Parser<TC> pc,
        Func<TA, TB, TC, TResult> build,
        IReadOnlyList<string>? labels = null) =>
        SplitMapImpl(delim, [pa.Box(), pb.Box(), pc.Box()], labels ?? ["_1", "_2", "_3"],
            v => build((TA)v[0]!, (TB)v[1]!, (TC)v[2]!));

    public static Parser<TResult> SplitMap<TA, TB, TC, TD, TResult>(
        string delim,
        Parser<TA> pa,
        Parser<TB> pb,
        Parser<TC> pc,
        Parser<TD> pd,
        Func<TA, TB, TC, TD, TResult> build,
        IReadOnlyList<string>? labels = null) =>
        SplitMapImpl(delim, [pa.Box(), pb.Box(), pc.Box(), pd.Box()], labels ?? ["_1", "_2", "_3", "_4"],
            v => build((TA)v[0]!, (TB)v[1]!, (TC)v[2]!, (TD)v[3]!));

    public static Parser<TResult> SplitMap<TA, TB, TC, TD, TE, TResult>(
        string delim,
        Parser<TA> pa,
        Parser<TB> pb,
        Parser<TC> pc,
        Parser<TD> pd,
        Parser<TE> pe,
        Func<TA, TB, TC, TD, TE, TResult> build,
        IReadOnlyList<string>? labels = null) =>
        SplitMapImpl(delim, [pa.Box(), pb.Box(), pc.Box(), pd.Box(), pe.Box()],
            labels ?? ["_1", "_2", "_3", "_4", "_5"],
            v => build((TA)v[0]!, (TB)v[1]!, (TC)v[2]!, (TD)v[3]!, (TE)v[4]!));

    public static Parser<TResult> SplitMap<TA, TB, TC, TD, TE, TF, TResult>(
        string delim,
        Parser<TA> pa,
        Parser<TB> pb,
        Parser<TC> pc,
        Parser<TD> pd,
        Parser<TE> pe,
        Parser<TF> pf,
        Func<TA, TB, TC, TD, TE, TF, TResult> build,
        IReadOnlyList<string>? labels = null) =>
        SplitMapImpl(delim, [pa.Box(), pb.Box(), pc.Box(), pd.Box(), pe.Box(), pf.Box()],
            labels ?? ["_1", "_2", "_3", "_4", "_5", "_6"],
            v => build((TA)v[0]!, (TB)v[1]!, (TC)v[2]!, (TD)v[3]!, (TE)v[4]!, (TF)v[5]!));

    private static Parser<TResult> SplitMapImpl<TResult>(
        string delim,
        IReadOnlyList<Parser<object?>> parsers,
        IReadOnlyList<string> labels,
        Func<IReadOnlyList<object?>, TResult> build) => s =>
    {
        var tokens = Regex.Split(s, delim);
        return ParserOps.ApplyParsers(tokens, parsers, labels).Map(build);
    };

    // --- Matches → value-tuple ---

    public static Parser<(TA, TB)> Matches<TA, TB>(
        Regex regex,
        Parser<TA> pa,
        Parser<TB> pb,
        IReadOnlyList<string>? labels = null) =>
        MatchMap(regex, pa, pb, static (a, b) => (a, b), labels);

    public static Parser<(TA, TB, TC)> Matches<TA, TB, TC>(
        Regex regex,
        Parser<TA> pa,
        Parser<TB> pb,
        Parser<TC> pc,
        IReadOnlyList<string>? labels = null) =>
        MatchMap(regex, pa, pb, pc, static (a, b, c) => (a, b, c), labels);

    public static Parser<(TA, TB, TC, TD)> Matches<TA, TB, TC, TD>(
        Regex regex,
        Parser<TA> pa,
        Parser<TB> pb,
        Parser<TC> pc,
        Parser<TD> pd,
        IReadOnlyList<string>? labels = null) =>
        MatchMap(regex, pa, pb, pc, pd, static (a, b, c, d) => (a, b, c, d), labels);

    public static Parser<(TA, TB)> Matches<TA, TB>(
        string pattern,
        Parser<TA> pa,
        Parser<TB> pb,
        IReadOnlyList<string>? labels = null) =>
        Matches(new Regex(pattern, RegexOptions.Compiled), pa, pb, labels);

    public static Parser<(TA, TB, TC)> Matches<TA, TB, TC>(
        string pattern,
        Parser<TA> pa,
        Parser<TB> pb,
        Parser<TC> pc,
        IReadOnlyList<string>? labels = null) =>
        Matches(new Regex(pattern, RegexOptions.Compiled), pa, pb, pc, labels);

    public static Parser<(TA, TB, TC, TD)> Matches<TA, TB, TC, TD>(
        string pattern,
        Parser<TA> pa,
        Parser<TB> pb,
        Parser<TC> pc,
        Parser<TD> pd,
        IReadOnlyList<string>? labels = null) =>
        Matches(new Regex(pattern, RegexOptions.Compiled), pa, pb, pc, pd, labels);

    // --- MatchMap: regex groups + build ---

    public static Parser<TResult> MatchMap<TA, TB, TResult>(
        Regex regex,
        Parser<TA> pa,
        Parser<TB> pb,
        Func<TA, TB, TResult> build,
        IReadOnlyList<string>? labels = null) =>
        MatchMapImpl(regex, [pa.Box(), pb.Box()], labels ?? ["_1", "_2"],
            v => build((TA)v[0]!, (TB)v[1]!));

    public static Parser<TResult> MatchMap<TA, TB, TC, TResult>(
        Regex regex,
        Parser<TA> pa,
        Parser<TB> pb,
        Parser<TC> pc,
        Func<TA, TB, TC, TResult> build,
        IReadOnlyList<string>? labels = null) =>
        MatchMapImpl(regex, [pa.Box(), pb.Box(), pc.Box()], labels ?? ["_1", "_2", "_3"],
            v => build((TA)v[0]!, (TB)v[1]!, (TC)v[2]!));

    public static Parser<TResult> MatchMap<TA, TB, TC, TD, TResult>(
        Regex regex,
        Parser<TA> pa,
        Parser<TB> pb,
        Parser<TC> pc,
        Parser<TD> pd,
        Func<TA, TB, TC, TD, TResult> build,
        IReadOnlyList<string>? labels = null) =>
        MatchMapImpl(regex, [pa.Box(), pb.Box(), pc.Box(), pd.Box()], labels ?? ["_1", "_2", "_3", "_4"],
            v => build((TA)v[0]!, (TB)v[1]!, (TC)v[2]!, (TD)v[3]!));

    public static Parser<TResult> MatchMap<TA, TB, TResult>(
        string pattern,
        Parser<TA> pa,
        Parser<TB> pb,
        Func<TA, TB, TResult> build,
        IReadOnlyList<string>? labels = null) =>
        MatchMap(new Regex(pattern, RegexOptions.Compiled), pa, pb, build, labels);

    public static Parser<TResult> MatchMap<TA, TB, TC, TResult>(
        string pattern,
        Parser<TA> pa,
        Parser<TB> pb,
        Parser<TC> pc,
        Func<TA, TB, TC, TResult> build,
        IReadOnlyList<string>? labels = null) =>
        MatchMap(new Regex(pattern, RegexOptions.Compiled), pa, pb, pc, build, labels);

    public static Parser<TResult> MatchMap<TA, TB, TC, TD, TResult>(
        string pattern,
        Parser<TA> pa,
        Parser<TB> pb,
        Parser<TC> pc,
        Parser<TD> pd,
        Func<TA, TB, TC, TD, TResult> build,
        IReadOnlyList<string>? labels = null) =>
        MatchMap(new Regex(pattern, RegexOptions.Compiled), pa, pb, pc, pd, build, labels);

    private static Parser<TResult> MatchMapImpl<TResult>(
        Regex regex,
        IReadOnlyList<Parser<object?>> parsers,
        IReadOnlyList<string> labels,
        Func<IReadOnlyList<object?>, TResult> build) => s =>
    {
        var m = regex.Match(s);
        if (!m.Success || m.Length != s.Length)
            return Parsed<TResult>.Fail("Regex did not match entire input");

        var groups = new List<string>(m.Groups.Count - 1);
        for (var i = 1; i < m.Groups.Count; i++)
            groups.Add(m.Groups[i].Value);

        return ParserOps.ApplyParsers(groups, parsers, labels).Map(build);
    };
}
