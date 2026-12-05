using System.Collections.Concurrent;
using System.Reflection;
using McKeyLib.Grid;

namespace McKeyLib.AocParse;

/// <summary>Layer 1 — type-driven <see cref="AoCParser.Of{T}"/> via the separator ladder.</summary>
internal static class Layer0
{
    private static readonly ConcurrentDictionary<Type, object> Cache = new();
    private static readonly ConcurrentDictionary<Type, object> ByClass = new();
    private static readonly ThreadLocal<HashSet<Type>> InProgress = new(() => []);

    static Layer0()
    {
        RegisterAtom(Primitives.Int);
        RegisterAtom(Primitives.Long);
        RegisterAtom(Primitives.Double);
        RegisterAtom(Primitives.BigInt);
        RegisterAtom(Primitives.Char);
        RegisterAtom(Primitives.Boolean);
        RegisterAtom(Primitives.Word);
        RegisterAtom(Primitives.Line);
        RegisterAtom(Primitives.Rest);
        RegisterAtom(Primitives.Digits);
        RegisterAtom(Primitives.Bits);
        RegisterAtom(Primitives.Dir);
        RegisterAtom(Primitives.Pos);
        RegisterAtom(Primitives.Board);
    }

    public static void Register<T>(IParse<T> parser)
    {
        ArgumentNullException.ThrowIfNull(parser);
        ByClass[typeof(T)] = parser;
        foreach (var key in Cache.Keys.Where(k => k == typeof(T) || GenericHead(k) == typeof(T)).ToList())
            Cache.TryRemove(key, out _);
        Cache.TryRemove(typeof(T), out _);
    }

    private static void RegisterAtom<T>(IParse<T> parser) => ByClass[typeof(T)] = parser;

    public static IParse<T> Of<T>() => (IParse<T>)Of(typeof(T));

    public static object Of(Type type)
    {
        if (Cache.TryGetValue(type, out var hit))
            return hit;

        var building = InProgress.Value!;
        if (!building.Add(type))
            throw new InvalidOperationException($"Cyclic type dependency: {TypeName(type)}");
        try
        {
            var built = Build(type);
            return Cache.GetOrAdd(type, built);
        }
        finally
        {
            building.Remove(type);
        }
    }

    public static string Explain(Type type, string sample)
    {
        var sb = new System.Text.StringBuilder();
        ExplainInto(type, sample, 0, sb);
        return sb.ToString();
    }

    private static object Build(Type type)
    {
        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Nullable<>))
        {
            var inner = type.GetGenericArguments()[0];
            return Invoke(nameof(WrapOpt), [inner]);
        }

        if (type.IsGenericType)
        {
            var def = type.GetGenericTypeDefinition();
            var args = type.GetGenericArguments();
            if (def == typeof(List<>) || def == typeof(IList<>) || def == typeof(IReadOnlyList<>))
                return Invoke(nameof(ListFromLadderOf), args);
            if (def == typeof(HashSet<>) || def == typeof(ISet<>))
                return Invoke(nameof(SetFromLadderOf), args);
            if (def == typeof(Lines<>))
                return Invoke(nameof(LinesOf), args);
            if (def == typeof(Blocks<>))
                return Invoke(nameof(BlocksOf), args);
            if (def == typeof(Sep<>))
                return Invoke(nameof(SepOf), args);
            if (def == typeof(Grid<>))
            {
                if (args[0] == typeof(char))
                    return Primitives.Board;
                throw new InvalidOperationException("AoCParser.Of: only Grid<char> is built-in (use DigitGrid or [Fmt])");
            }

            if (def == typeof(ValueTuple<,>))
                return Invoke(nameof(Product2Of), args);
            if (def == typeof(ValueTuple<,,>))
                return Invoke(nameof(Product3Of), args);
            if (def == typeof(ValueTuple<,,,>))
                return Invoke(nameof(Product4Of), args);
        }

        if (type.IsArray && type.GetArrayRank() == 1)
        {
            var elem = type.GetElementType()!;
            if (type == typeof(int[]))
                return ListFromLadder(Primitives.Int).Map(l => l.ToArray());
            if (type == typeof(long[]))
                return ListFromLadder(Primitives.Long).Map(l => l.ToArray());
            return Invoke(nameof(ArrayFromLadderOf), [elem]);
        }

        if (ByClass.TryGetValue(type, out var atom))
            return atom;

        if (type.IsEnum)
            return Invoke(nameof(EnumOf), [type]);

        var sum = TrySum(type);
        if (sum is not null)
            return sum;

        var derived = FmtDerive.TryOf(type);
        if (derived is not null)
            return derived;

        throw new InvalidOperationException(
            $"No Parse for {TypeName(type)}. Built-ins: primitives, Word/Line/Rest/Digits/Bits, " +
            "Dir/Pos, Grid<char>, List/HashSet/Array, ValueTuple, Lines/Blocks/Sep. " +
            "There is no IParse<string> — use Word, Line, or Rest. " +
            "Records need AoCParser.Fmt / [Fmt] (Layer 2). Or AoCParser.Register<T>(…).");
    }

    private static IParse<T?> WrapOpt<T>() => Combinators.Opt(Of<T>());

    private static IParse<List<T>> ListFromLadderOf<T>() => ListFromLadder(Of<T>());

    private static IParse<HashSet<T>> SetFromLadderOf<T>() =>
        ListFromLadder(Of<T>()).Map(l => l.ToHashSet());

    private static IParse<T[]> ArrayFromLadderOf<T>() =>
        ListFromLadder(Of<T>()).Map(l => l.ToArray());

    private static IParse<Lines<T>> LinesOf<T>() =>
        Combinators.Lines(Of<T>()).Map(l => new Lines<T>(l));

    private static IParse<Blocks<T>> BlocksOf<T>() =>
        Combinators.Blocks(Of<T>()).Map(l => new Blocks<T>(l));

    private static IParse<Sep<T>> SepOf<T>() =>
        Combinators.SepBy(Of<T>(), ",").Map(l => new Sep<T>(l));

    private static IParse<TEnum> EnumOf<TEnum>() where TEnum : struct, Enum =>
        EnumParse.Of<TEnum>();

    private static IParse<(TA, TB)> Product2Of<TA, TB>() => Product2(Of<TA>(), Of<TB>());

    private static IParse<(TA, TB, TC)> Product3Of<TA, TB, TC>() =>
        Product3(Of<TA>(), Of<TB>(), Of<TC>());

    private static IParse<(TA, TB, TC, TD)> Product4Of<TA, TB, TC, TD>() =>
        Product4(Of<TA>(), Of<TB>(), Of<TC>(), Of<TD>());

    internal static IParse<List<T>> ListFromLadder<T>(IParse<T> p) =>
        new FuncParse<List<T>>(
            c =>
            {
                var start = c.AbsolutePos;
                var end = c.Limit;
                var origin = c.Origin;
                var coreEnd = Sep.StripTrailingLFs(origin, start, end);
                if (coreEnd <= start)
                {
                    c.AdvanceToEnd();
                    return Parsed<List<T>>.Success([]);
                }

                var sep = Sep.Choose(origin, start, coreEnd);
                Parsed<List<T>> parsed;
                if (sep is Sep.Glued)
                {
                    var sub = Cursor.FromWindow(origin, start, coreEnd);
                    parsed = Combinators.Glued(p).ParseFrom(sub) switch
                    {
                        Parsed<List<T>>.Err e => Parsed<List<T>>.Fail(
                            e.Error.Committed || sub.AbsolutePos > start
                                ? e.Error.AsCommitted()
                                : e.Error),
                        Parsed<List<T>>.Ok ok => sub.ExpectEndExact() switch
                        {
                            Parsed<Unit>.Ok => Parsed<List<T>>.Success(ok.Value),
                            Parsed<Unit>.Err e => Parsed<List<T>>.Fail(e.Error.AsCommitted()),
                            _ => throw new InvalidOperationException(),
                        },
                        _ => throw new InvalidOperationException(),
                    };
                }
                else
                {
                    var ranges = Sep.SplitRanges(origin, start, coreEnd, sep);
                    parsed = Combinators.CollectWindows(p, origin, ranges, i => $"[{i}]")
                        .CommitIfErr();
                }

                switch (parsed)
                {
                    case Parsed<List<T>>.Ok ok:
                        c.AdvanceToEnd();
                        return ok;
                    case Parsed<List<T>>.Err err:
                        return Parsed<List<T>>.Fail(
                            err.Error.WithMessage($"{err.Error.Message}; {Combinators.LadderHint(sep)}"));
                    default:
                        throw new InvalidOperationException();
                }
            });

    private static object? TrySum(Type type)
    {
        if (type.IsValueType || type.IsEnum || type.IsSealed || !type.IsAbstract)
            return null;
        if (type.IsGenericType || type == typeof(object))
            return null;

        var derived = FindFmtSubtypes(type);
        if (derived.Count == 0)
            return null;
        return Invoke(nameof(SumOf), [type]);
    }

    private static IParse<T> SumOf<T>()
    {
        var derived = FindFmtSubtypes(typeof(T));
        var parsers = derived.Select(t => (Type: t, Parser: (IParse<object>)BoxParser(Of(t), t))).ToArray();
        var expected = string.Join(" | ", derived.Select(t => t.Name));
        return new FuncParse<T>(
            c =>
            {
                var mark = c.AbsolutePos;
                ParseError? best = null;
                var committedTo = mark;
                foreach (var (_, p) in parsers)
                {
                    c.Restore(mark);
                    switch (p.ParseFrom(c))
                    {
                        case Parsed<object>.Ok ok:
                            return Parsed<T>.Success((T)ok.Value);
                        case Parsed<object>.Err e:
                            if (c.AbsolutePos > committedTo)
                                committedTo = c.AbsolutePos;
                            best = ParseError.Better(best, e.Error);
                            break;
                    }
                }

                if (best is not null && (committedTo > mark || best.Offset > mark))
                {
                    c.Restore(committedTo);
                    return Parsed<T>.Fail(best);
                }

                c.Restore(mark);
                return Parsed<T>.Fail(c.Error($"expected {expected}"));
            });
    }

    private static List<Type> FindFmtSubtypes(Type baseType)
    {
        var found = new List<Type>();
        foreach (var t in SafeGetTypes(baseType.Assembly))
        {
            if (t is null || t == baseType || t.IsAbstract || t.IsInterface)
                continue;
            if (!baseType.IsAssignableFrom(t))
                continue;
            if (t.GetCustomAttribute<FmtAttribute>() is not null || IsSingleFieldProduct(t))
                found.Add(t);
        }

        found.Sort((a, b) => a.MetadataToken.CompareTo(b.MetadataToken));
        return found;
    }

    private static bool IsSingleFieldProduct(Type type)
    {
        var ctor = FmtDerive.PrimaryCtor(type);
        return ctor is not null && ctor.GetParameters().Length == 1;
    }

    private static IEnumerable<Type?> SafeGetTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException e)
        {
            return e.Types;
        }
    }

    private static IParse<object> BoxParser(object parser, Type type)
    {
        var mi = typeof(Layer0).GetMethod(nameof(BoxParserOf), BindingFlags.NonPublic | BindingFlags.Static)!;
        return (IParse<object>)mi.MakeGenericMethod(type).Invoke(null, [parser])!;
    }

    private static IParse<object> BoxParserOf<T>(IParse<T> p) =>
        new FuncParse<object>(c => p.ParseFrom(c).Map(v => (object)v!));

    private static IParse<(TA, TB)> Product2<TA, TB>(IParse<TA> pa, IParse<TB> pb) =>
        new FuncParse<(TA, TB)>(
            c => pa.ParseFrom(c).FlatMap(a =>
                c.ExpectHSpace().FlatMap(_ => pb.ParseFrom(c).Map(b => (a, b)))));

    private static IParse<(TA, TB, TC)> Product3<TA, TB, TC>(IParse<TA> pa, IParse<TB> pb, IParse<TC> pc) =>
        new FuncParse<(TA, TB, TC)>(
            c => pa.ParseFrom(c).FlatMap(a =>
                c.ExpectHSpace().FlatMap(_ => pb.ParseFrom(c).FlatMap(b =>
                    c.ExpectHSpace().FlatMap(_ => pc.ParseFrom(c).Map(c0 => (a, b, c0)))))));

    private static IParse<(TA, TB, TC, TD)> Product4<TA, TB, TC, TD>(
        IParse<TA> pa, IParse<TB> pb, IParse<TC> pc, IParse<TD> pd) =>
        new FuncParse<(TA, TB, TC, TD)>(
            c => pa.ParseFrom(c).FlatMap(a =>
                c.ExpectHSpace().FlatMap(_ => pb.ParseFrom(c).FlatMap(b =>
                    c.ExpectHSpace().FlatMap(_ => pc.ParseFrom(c).FlatMap(c0 =>
                        c.ExpectHSpace().FlatMap(_ => pd.ParseFrom(c).Map(d => (a, b, c0, d)))))))));

    private static object Invoke(string name, Type[] typeArgs)
    {
        var mi = typeof(Layer0).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static)
                 ?? throw new InvalidOperationException($"Layer0 missing {name}");
        return mi.MakeGenericMethod(typeArgs).Invoke(null, null)!;
    }

    private static Type? GenericHead(Type t) =>
        t.IsGenericType ? t.GetGenericArguments()[0] : null;

    private static void ExplainInto(Type type, string sample, int depth, System.Text.StringBuilder sb)
    {
        var pad = new string(' ', depth * 2);
        var name = TypeName(type);
        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Nullable<>))
        {
            sb.Append(pad).Append(name).AppendLine("?");
            ExplainInto(type.GetGenericArguments()[0], sample, depth + 1, sb);
            return;
        }

        if (IsListLike(type))
        {
            sb.Append(pad).Append(name).Append(" — ").AppendLine(Sep.Explain(sample));
            var child = ElemType(type);
            var core = Sep.StripTrailingLFs(Cursor.NormalizeNewlines(sample));
            var sep = Sep.Choose(core);
            var ranges = Sep.SplitRanges(core, 0, core.Length, sep);
            var chunk = ranges.Count == 0 ? null : core[ranges[0].Lo..ranges[0].Hi];
            if (child is not null && chunk is not null)
                ExplainInto(child, chunk, depth + 1, sb);
            return;
        }

        if (type.IsGenericType)
        {
            var def = type.GetGenericTypeDefinition();
            if (def == typeof(Lines<>))
            {
                sb.Append(pad).Append(name).AppendLine(" — forced lines");
                return;
            }

            if (def == typeof(Blocks<>))
            {
                sb.Append(pad).Append(name).AppendLine(" — forced blocks");
                return;
            }

            if (def == typeof(Sep<>))
            {
                sb.Append(pad).Append(name).AppendLine(" — forced comma");
                return;
            }

            if (def.Name.StartsWith("ValueTuple", StringComparison.Ordinal))
            {
                sb.Append(pad).Append(name).AppendLine(" — whitespace product");
                return;
            }
        }

        sb.Append(pad).AppendLine(name);
    }

    private static bool IsListLike(Type type)
    {
        if (type.IsArray)
            return true;
        if (!type.IsGenericType)
            return false;
        var def = type.GetGenericTypeDefinition();
        return def == typeof(List<>) || def == typeof(IList<>) || def == typeof(IReadOnlyList<>)
               || def == typeof(HashSet<>) || def == typeof(ISet<>);
    }

    private static Type? ElemType(Type type)
    {
        if (type.IsArray)
            return type.GetElementType();
        return type.IsGenericType ? type.GetGenericArguments()[0] : null;
    }

    internal static string TypeName(Type type)
    {
        if (type.IsGenericType)
        {
            var name = type.Name;
            var tick = name.IndexOf('`');
            if (tick >= 0)
                name = name[..tick];
            var args = string.Join(", ", type.GetGenericArguments().Select(TypeName));
            return $"{name}<{args}>";
        }

        return type.Name;
    }
}


