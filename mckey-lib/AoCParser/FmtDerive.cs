using System.Collections;
using System.Reflection;

namespace McKeyLib.AocParse;

/// <summary>Runtime Layer 2: <c>[Fmt]</c> / <see cref="AoCParser.Fmt{T}"/> → combinators.</summary>
internal static class FmtDerive
{
    private abstract record Step
    {
        public sealed record Effect(Func<Cursor, Parsed<Unit>> Run) : Step;
        public sealed record Bind(int Idx, Func<Cursor, Parsed<object?>> Run) : Step;
    }

    public static object? TryOf(Type type)
    {
        var ctor = PrimaryCtor(type);
        if (ctor is null)
            return null;
        var ps = ctor.GetParameters();
        if (ps.Length == 0)
            return null;
        var fmt = type.GetCustomAttribute<FmtAttribute>();
        string? template = fmt?.Template;
        var margin = fmt?.Margin ?? false;
        if (template is null)
        {
            if (ps.Length == 1 && ps[0].Name is { } n)
                template = "{" + n + "}";
            else
                return null;
        }

        return InvokeBuild(type, ctor, ps, template, margin);
    }

    public static IParse<T> Build<T>(string template)
    {
        var type = typeof(T);
        var ctor = PrimaryCtor(type)
                   ?? throw new InvalidOperationException($"AoCParser.Fmt: no public constructor for {type.Name}");
        var ps = ctor.GetParameters();
        return (IParse<T>)InvokeBuild(type, ctor, ps, template, margin: false);
    }

    private static object InvokeBuild(Type type, ConstructorInfo ctor, ParameterInfo[] ps, string template, bool margin)
    {
        var mi = typeof(FmtDerive).GetMethod(nameof(BuildTyped), BindingFlags.NonPublic | BindingFlags.Static)!;
        return mi.MakeGenericMethod(type).Invoke(null, [ctor, ps, template, margin])!;
    }

    private static IParse<T> BuildTyped<T>(ConstructorInfo ctor, ParameterInfo[] ps, string template, bool margin)
    {
        var typeName = typeof(T).Name;
        var labels = ps.Select(p => p.Name ?? throw new InvalidOperationException($"unnamed parameter on {typeName}")).ToArray();
        IReadOnlyList<TItem> items;
        try
        {
            if (margin && !Template.HasMarginMarker(template))
            {
                throw new InvalidOperationException(
                    $"[Fmt] for {typeName}: Margin = true requires a | margin marker on at least one line");
            }

            items = Template.Parse(template, margin);
        }
        catch (TemplateException e)
        {
            throw new InvalidOperationException($"[Fmt] template error for {typeName}: {e.Message}", e);
        }

        var resolved = ValidateAndResolve(items, labels, ps, typeName);
        var steps = CompileSteps(items, resolved, ps, typeName);

        return new FuncParse<T>(
            c =>
            {
                var slots = new object?[labels.Length];
                foreach (var step in steps)
                {
                    switch (step)
                    {
                        case Step.Effect effect:
                            switch (effect.Run(c))
                            {
                                case Parsed<Unit>.Ok:
                                    break;
                                case Parsed<Unit>.Err err:
                                    return Parsed<T>.Fail(err.Error.WithTemplate(template));
                            }

                            break;
                        case Step.Bind bind:
                            switch (bind.Run(c))
                            {
                                case Parsed<object?>.Ok ok:
                                    slots[bind.Idx] = ok.Value;
                                    break;
                                case Parsed<object?>.Err err:
                                    return Parsed<T>.Fail(err.Error.WithTemplate(template));
                            }

                            break;
                    }
                }

                try
                {
                    return Parsed<T>.Success((T)ctor.Invoke(slots)!);
                }
                catch (Exception e)
                {
                    var inner = e.InnerException ?? e;
                    return Parsed<T>.Fail(c.Error($"Failed to construct {typeName}: {inner.Message}"));
                }
            });
    }

    private sealed record Resolved(Dictionary<string, int> NameToIdx, Dictionary<string, string> TemplateToLabel);

    private static Resolved ValidateAndResolve(
        IReadOnlyList<TItem> items,
        string[] labels,
        ParameterInfo[] ps,
        string typeName)
    {
        var used = items.OfType<TItem.Field>().Select(f => f.Name).ToList();
        var templateToLabel = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var name in used.Distinct(StringComparer.Ordinal))
        {
            var hits = labels.Where(l => string.Equals(l, name, StringComparison.OrdinalIgnoreCase)).ToArray();
            if (hits.Length == 0)
            {
                throw new InvalidOperationException(
                    $"[Fmt] for {typeName} references unknown field(s): {name}. " +
                    $"Available: {string.Join(", ", labels.OrderBy(x => x))}");
            }

            if (hits.Length > 1)
            {
                throw new InvalidOperationException(
                    $"[Fmt] for {typeName}: field '{name}' is ambiguous between {string.Join(", ", hits)}");
            }

            templateToLabel[name] = hits[0];
        }

        var boundLabels = templateToLabel.Values.ToHashSet(StringComparer.Ordinal);
        var missing = labels.Where(l => !boundLabels.Contains(l)).ToArray();
        if (missing.Length > 0)
        {
            throw new InvalidOperationException(
                $"[Fmt] for {typeName} must bind all fields; missing: {string.Join(", ", missing.OrderBy(x => x))}");
        }

        var dup = used.GroupBy(x => x, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1).Select(g => g.Key).ToArray();
        if (dup.Length > 0)
            throw new InvalidOperationException($"[Fmt] for {typeName} binds field(s) more than once: {string.Join(", ", dup)}");

        var nameToIdx = labels.Select((l, i) => (l, i)).ToDictionary(x => x.l, x => x.i, StringComparer.Ordinal);
        var nameToType = labels.Select((l, i) => (l, ps[i].ParameterType)).ToDictionary(x => x.l, x => x.ParameterType, StringComparer.Ordinal);
        ValidateCollectionSpecs(items, templateToLabel, nameToType, typeName);
        ValidateUnboundedBoundaries(items, templateToLabel, nameToType, typeName);
        return new Resolved(nameToIdx, templateToLabel);
    }

    private static void ValidateCollectionSpecs(
        IReadOnlyList<TItem> items,
        Dictionary<string, string> templateToLabel,
        Dictionary<string, Type> nameToType,
        string typeName)
    {
        var solo = IsSoloCollectionTemplate(items, templateToLabel, nameToType);
        foreach (var item in items)
        {
            if (item is not TItem.Field field)
                continue;
            var label = templateToLabel[field.Name];
            var type = nameToType[label];
            if (field.Spec is not null)
            {
                if (!IsCollectionType(type))
                {
                    throw new InvalidOperationException(
                        $"Field '{field.Name}: {Layer0.TypeName(type)}' uses :separator but is not List/HashSet/Array");
                }
            }
            else if (IsCollectionType(type) && !solo)
            {
                throw new InvalidOperationException(
                    $"[Fmt] for {typeName}: collection field '{field.Name}' needs an explicit :spec (:hws, :line, :blocks, :glued, :comma, or a literal); the Layer 1 separator ladder is not used inside [Fmt]");
            }
        }
    }

    private static bool IsSoloCollectionTemplate(
        IReadOnlyList<TItem> items,
        Dictionary<string, string> templateToLabel,
        Dictionary<string, Type> nameToType)
    {
        if (items.Count != 1 || items[0] is not TItem.Field { Spec: null } field)
            return false;
        var label = templateToLabel[field.Name];
        return IsCollectionType(nameToType[label]);
    }

    internal static bool IsCollectionType(Type type)
    {
        if (type.IsArray && type.GetArrayRank() == 1)
            return true;
        if (!type.IsGenericType)
            return false;
        var def = type.GetGenericTypeDefinition();
        return def == typeof(List<>) || def == typeof(IList<>) || def == typeof(IReadOnlyList<>)
               || def == typeof(HashSet<>) || def == typeof(ISet<>)
               || def == typeof(Lines<>) || def == typeof(Blocks<>) || def == typeof(Sep<>);
    }

    internal static bool IsBoundedLeaf(Type type) => SelfDelimited.Is(type);

    private static void ValidateUnboundedBoundaries(
        IReadOnlyList<TItem> items,
        Dictionary<string, string> templateToLabel,
        Dictionary<string, Type> nameToType,
        string typeName)
    {
        for (var i = 0; i < items.Count; i++)
        {
            if (items[i] is not TItem.Field field)
                continue;
            var label = templateToLabel[field.Name];
            var type = nameToType[label];
            if (field.Spec is null && IsBoundedLeaf(type))
                continue;

            var next = i + 1 < items.Count ? items[i + 1] : null;
            switch (next)
            {
                case null:
                    break;
                case TItem.Lit { Text.Length: > 0 }:
                    break;
                case TItem.Lit:
                    throw new InvalidOperationException(
                        $"[Fmt] for {typeName}: unbounded field '{field.Name}' must be followed by a non-empty literal boundary");
                case TItem.SoftWs:
                    var extra = IsCollectionType(type) ? ", or use :glued" : ", or use a Layer-3 parser";
                    throw new InvalidOperationException(
                        $"[Fmt] for {typeName}: unbounded field '{field.Name}' must be followed by a non-empty literal, not ~ (move optional whitespace after a mandatory literal{extra})");
                case TItem.Field other:
                    throw new InvalidOperationException(
                        $"[Fmt] for {typeName}: unbounded field '{field.Name}' must be followed by a non-empty literal boundary (next is {{{other.Name}}})");
            }
        }
    }

    private static Type UnwrapNullable(Type type) =>
        type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Nullable<>)
            ? type.GetGenericArguments()[0]
            : type;

    private static List<Step> CompileSteps(
        IReadOnlyList<TItem> items,
        Resolved resolved,
        ParameterInfo[] ps,
        string typeName)
    {
        var steps = new List<Step>();
        var i = 0;
        while (i < items.Count)
        {
            switch (items[i])
            {
                case TItem.Lit lit:
                    var text = lit.Text;
                    steps.Add(new Step.Effect(c => Combinators.Lit(text).ParseFrom(c)));
                    i++;
                    break;
                case TItem.SoftWs:
                    steps.Add(new Step.Effect(c => Combinators.SoftWs.ParseFrom(c)));
                    i++;
                    break;
                case TItem.Field field:
                {
                    var label = resolved.TemplateToLabel[field.Name];
                    var idx = resolved.NameToIdx[label];
                    var param = ps[idx];
                    var fieldType = param.ParameterType;
                    var nextLit = items.ElementAtOrDefault(i + 1) is TItem.Lit nl ? nl.Text : null;
                    var isolate = nextLit is not null && (field.Spec is not null || !IsBoundedLeaf(fieldType));
                    var bind = BindField(field.Name, fieldType, field.Spec, isolate ? nextLit : null, typeName);
                    steps.Add(new Step.Bind(idx, bind));
                    i += isolate ? 2 : 1;
                    break;
                }
            }
        }

        return steps;
    }

    private static Func<Cursor, Parsed<object?>> BindField(
        string name,
        Type type,
        string? spec,
        string? nextLit,
        string typeName)
    {
        if (spec is not null)
            return CollParse(type, name, spec, nextLit, typeName);

        if (nextLit is not null)
        {
            var p = FieldParser(type);
            var stop = nextLit;
            return c => Box(Combinators.Field(name, Combinators.ValueUntil(stop, p)).ParseFrom(c));
        }

        {
            var p = FieldParser(type);
            return c => Box(Combinators.Field(name, p).ParseFrom(c));
        }
    }

    private static IParse<object?> FieldParser(Type type) => BoxParser(Layer0.Of(type), type);

    private static IParse<object?> BoxParser(object parser, Type type)
    {
        var mi = typeof(FmtDerive).GetMethod(nameof(BoxParserOf), BindingFlags.NonPublic | BindingFlags.Static)!;
        return (IParse<object?>)mi.MakeGenericMethod(type).Invoke(null, [parser])!;
    }

    private static IParse<object?> BoxParserOf<T>(IParse<T> p) =>
        new FuncParse<object?>(c => p.ParseFrom(c).Map(v => (object?)v));

    private static Func<Cursor, Parsed<object?>> CollParse(
        Type type,
        string name,
        string spec,
        string? stop,
        string typeName)
    {
        var (elemType, materialize) = CollectionShape(type, name, typeName);
        var elem = FieldParser(elemType);
        IParse<List<object?>> listP = stop is not null
            ? Combinators.SepUntil(spec, stop, elem)
            : Combinators.SepBy(elem, spec);
        var named = Combinators.Field(name, listP);
        return c => named.ParseFrom(c).Map(materialize);
    }

    private static (Type Elem, Func<List<object?>, object?> Materialize) CollectionShape(
        Type type,
        string name,
        string typeName)
    {
        if (type == typeof(int[]))
            return (typeof(int), xs => xs.Cast<int>().ToArray());
        if (type == typeof(long[]))
            return (typeof(long), xs => xs.Cast<long>().ToArray());
        if (type.IsArray && type.GetArrayRank() == 1)
        {
            var e = type.GetElementType()!;
            return (e, xs =>
            {
                var arr = Array.CreateInstance(e, xs.Count);
                for (var i = 0; i < xs.Count; i++)
                    arr.SetValue(xs[i], i);
                return arr;
            });
        }

        if (type.IsGenericType)
        {
            var def = type.GetGenericTypeDefinition();
            var e = type.GetGenericArguments()[0];
            if (def == typeof(List<>) || def == typeof(IList<>) || def == typeof(IReadOnlyList<>))
            {
                return (e, xs =>
                {
                    var listType = typeof(List<>).MakeGenericType(e);
                    var list = (IList)Activator.CreateInstance(listType)!;
                    foreach (var x in xs)
                        list.Add(x);
                    return list;
                });
            }

            if (def == typeof(HashSet<>) || def == typeof(ISet<>))
            {
                return (e, xs =>
                {
                    var setType = typeof(HashSet<>).MakeGenericType(e);
                    var inst = Activator.CreateInstance(setType)!;
                    var add = setType.GetMethod("Add")!;
                    foreach (var x in xs)
                        add.Invoke(inst, [x]);
                    return inst;
                });
            }

            if (def == typeof(Sep<>))
                return (e, xs => Activator.CreateInstance(type, ToListOf(e, xs))!);
            if (def == typeof(Lines<>))
                return (e, xs => Activator.CreateInstance(type, ToListOf(e, xs))!);
            if (def == typeof(Blocks<>))
                return (e, xs => Activator.CreateInstance(type, ToListOf(e, xs))!);
        }

        throw new InvalidOperationException(
            $"Field '{name}: {Layer0.TypeName(type)}' on {typeName} uses :separator but is not List/HashSet/Array");
    }

    private static object ToListOf(Type elem, List<object?> xs)
    {
        var listType = typeof(List<>).MakeGenericType(elem);
        var list = (IList)Activator.CreateInstance(listType)!;
        foreach (var x in xs)
            list.Add(x);
        return list;
    }

    private static Parsed<object?> Box<T>(Parsed<T> r) => r switch
    {
        Parsed<T>.Ok ok => Parsed<object?>.Success(ok.Value),
        Parsed<T>.Err err => Parsed<object?>.Fail(err.Error),
        _ => throw new InvalidOperationException(),
    };

    internal static ConstructorInfo? PrimaryCtor(Type type)
    {
        ConstructorInfo? best = null;
        foreach (var ctor in type.GetConstructors(BindingFlags.Public | BindingFlags.Instance))
        {
            var ps = ctor.GetParameters();
            if (ps.Length == 1 && ps[0].ParameterType == type)
                continue;
            if (best is null || ps.Length > best.GetParameters().Length)
                best = ctor;
        }

        return best;
    }
}
