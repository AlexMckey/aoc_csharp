using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace McKeyLib.AocParse.Gen;

[Generator]
public sealed class FmtGenerator : IIncrementalGenerator
{
    public const string UnknownField = "AOC001";
    public const string MissingField = "AOC002";
    public const string DuplicateField = "AOC003";
    public const string TemplateError = "AOC004";
    public const string AdjacentNumeric = "AOC005";
    public const string CollectionSpec = "AOC006";
    public const string PrefixShadow = "AOC007";
    public const string NotACollection = "AOC008";
    public const string UnboundedBoundary = "AOC009";

    private static readonly SymbolDisplayFormat TypeFmt =
        SymbolDisplayFormat.FullyQualifiedFormat.WithMiscellaneousOptions(
            SymbolDisplayMiscellaneousOptions.EscapeKeywordIdentifiers
            | SymbolDisplayMiscellaneousOptions.UseSpecialTypes
            | SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var types = context.SyntaxProvider.ForAttributeWithMetadataName(
            "McKeyLib.AocParse.FmtAttribute",
            static (node, _) => node is TypeDeclarationSyntax,
            static (ctx, _) => Extract(ctx));

        var collected = types.Collect();
        context.RegisterSourceOutput(collected, static (spc, models) => EmitAll(spc, models));
    }

    private static FmtModel? Extract(GeneratorAttributeSyntaxContext ctx)
    {
        if (ctx.TargetSymbol is not INamedTypeSymbol type)
            return null;

        string? template = null;
        var margin = false;
        Location loc = ctx.TargetNode.GetLocation();
        foreach (var attr in ctx.Attributes)
        {
            if (attr.ConstructorArguments.Length > 0 && attr.ConstructorArguments[0].Value is string s)
            {
                template = s;
                loc = attr.ApplicationSyntaxReference?.GetSyntax().GetLocation() ?? loc;
            }

            foreach (var named in attr.NamedArguments)
            {
                if (named.Key == "Margin" && named.Value.Value is bool b)
                    margin = b;
            }
        }

        if (template is null)
            return null;

        IMethodSymbol? ctor = null;
        foreach (var c in type.InstanceConstructors)
        {
            if (c.DeclaredAccessibility != Accessibility.Public)
                continue;
            if (c.Parameters.Length == 1 &&
                SymbolEqualityComparer.Default.Equals(c.Parameters[0].Type, type))
                continue;
            if (ctor is null || c.Parameters.Length > ctor.Parameters.Length)
                ctor = c;
        }

        if (ctor is null)
            return null;

        var ps = new List<ParamModel>();
        foreach (var p in ctor.Parameters)
        {
            if (p.Name is not { Length: > 0 })
                continue;
            ps.Add(ParamModel.From(p));
        }

        var baseType = type.BaseType;
        string? baseFqn = null;
        var baseAbstract = false;
        if (baseType is { SpecialType: not SpecialType.System_Object } &&
            baseType.SpecialType != SpecialType.System_ValueType &&
            baseType.TypeKind == TypeKind.Class)
        {
            baseFqn = baseType.ToDisplayString(TypeFmt);
            baseAbstract = baseType.IsAbstract;
        }

        return new FmtModel(
            type.ToDisplayString(TypeFmt),
            type.Name,
            template,
            margin,
            ps.ToImmutableArray(),
            loc,
            baseFqn,
            baseAbstract,
            type.MetadataToken);
    }

    private static void EmitAll(SourceProductionContext spc, ImmutableArray<FmtModel?> models)
    {
        var ok = new List<FmtModel>();
        foreach (var model in models)
        {
            if (model is null)
                continue;
            if (Validate(spc, model) is { } parsed)
            {
                ok.Add(model);
                var src = FmtEmit.Product(model, parsed);
                if (src is not null)
                    spc.AddSource(HintName(model.FullName), src);
            }
        }

        foreach (var g in ok
                     .Where(m => m.BaseIsAbstract && m.BaseFullName is not null)
                     .GroupBy(m => m.BaseFullName!, StringComparer.Ordinal))
        {
            var ordered = g.OrderBy(m => m.MetadataToken).ToList();
            WarnPrefixConflicts(spc, g.Key, ordered);
            spc.AddSource(HintName(g.Key + "_Sum"), FmtEmit.Sum(g.Key, ordered));
        }
    }

    private static List<FmtTemplate.Item>? Validate(SourceProductionContext spc, FmtModel model)
    {
        if (model.Margin && !FmtTemplate.HasMarginMarker(model.Template))
        {
            spc.ReportDiagnostic(Diagnostic.Create(
                Rules.Template,
                model.Location,
                model.TypeName,
                "Margin = true requires a | margin marker on at least one line"));
            return null;
        }

        var err = FmtTemplate.TryParse(model.Template, out var items, out _, out var used, model.Margin);
        if (err is not null)
        {
            spc.ReportDiagnostic(Diagnostic.Create(Rules.Template, model.Location, model.TypeName, err));
            return null;
        }

        var labels = model.Params.Select(p => p.Name).ToList();
        var known = new HashSet<string>(labels, StringComparer.OrdinalIgnoreCase);
        var unknown = used.Where(n => !known.Contains(n)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (unknown.Count > 0)
        {
            spc.ReportDiagnostic(Diagnostic.Create(
                Rules.Unknown,
                model.Location,
                model.TypeName,
                string.Join(", ", unknown),
                string.Join(", ", labels.OrderBy(x => x))));
            return null;
        }

        var bound = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var n in used)
        {
            var hit = labels.First(l => string.Equals(l, n, StringComparison.OrdinalIgnoreCase));
            bound.Add(hit);
        }

        var missing = labels.Where(l => !bound.Contains(l)).ToList();
        if (missing.Count > 0)
        {
            spc.ReportDiagnostic(Diagnostic.Create(
                Rules.Missing,
                model.Location,
                model.TypeName,
                string.Join(", ", missing.OrderBy(x => x))));
            return null;
        }

        var dups = used.GroupBy(x => x, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToList();
        if (dups.Count > 0)
        {
            spc.ReportDiagnostic(Diagnostic.Create(
                Rules.Duplicate,
                model.Location,
                model.TypeName,
                string.Join(", ", dups)));
            return null;
        }

        var solo = items.Count == 1
                   && items[0] is FmtTemplate.Item.Field { Spec: null } only
                   && model.Params.First(x => string.Equals(x.Name, only.Name, StringComparison.OrdinalIgnoreCase)).Coll
                   != CollKind.None;

        foreach (var item in items.OfType<FmtTemplate.Item.Field>())
        {
            var p = model.Params.First(x => string.Equals(x.Name, item.Name, StringComparison.OrdinalIgnoreCase));
            if (item.Spec is not null)
            {
                if (p.Coll == CollKind.None)
                {
                    spc.ReportDiagnostic(Diagnostic.Create(
                        Rules.NotCollection,
                        model.Location,
                        model.TypeName,
                        item.Name,
                        p.TypeFqn));
                    return null;
                }
            }
            else if (p.Coll != CollKind.None && !solo)
            {
                spc.ReportDiagnostic(Diagnostic.Create(
                    Rules.Collection,
                    model.Location,
                    model.TypeName,
                    item.Name));
                return null;
            }
        }

        for (var i = 0; i < items.Count; i++)
        {
            if (items[i] is not FmtTemplate.Item.Field field)
                continue;
            var p = model.Params.First(x => string.Equals(x.Name, field.Name, StringComparison.OrdinalIgnoreCase));
            if (field.Spec is null && p.IsBoundedLeaf)
                continue;

            var next = i + 1 < items.Count ? items[i + 1] : null;
            if (next is null || next is FmtTemplate.Item.Lit { Text.Length: > 0 })
                continue;

            if (next is FmtTemplate.Item.SoftWs)
            {
                spc.ReportDiagnostic(Diagnostic.Create(
                    Rules.Unbounded,
                    model.Location,
                    model.TypeName,
                    field.Name,
                    "must be followed by a non-empty literal, not ~"));
                return null;
            }

            if (next is FmtTemplate.Item.Field other)
            {
                spc.ReportDiagnostic(Diagnostic.Create(
                    Rules.Unbounded,
                    model.Location,
                    model.TypeName,
                    field.Name,
                    $"must be followed by a non-empty literal boundary (next is {{{other.Name}}})"));
                return null;
            }

            if (next is FmtTemplate.Item.Lit)
            {
                spc.ReportDiagnostic(Diagnostic.Create(
                    Rules.Unbounded,
                    model.Location,
                    model.TypeName,
                    field.Name,
                    "must be followed by a non-empty literal boundary"));
                return null;
            }
        }

        WarnAdjacentNumeric(spc, model, items);
        return items;
    }

    private static void WarnAdjacentNumeric(
        SourceProductionContext spc,
        FmtModel model,
        List<FmtTemplate.Item> items)
    {
        string? pending = null;
        string? pendingType = null;
        foreach (var item in items)
        {
            switch (item)
            {
                case FmtTemplate.Item.SoftWs:
                    break;
                case FmtTemplate.Item.Lit { Text.Length: 0 }:
                    break;
                case FmtTemplate.Item.Lit:
                    pending = null;
                    pendingType = null;
                    break;
                case FmtTemplate.Item.Field field:
                    var p = model.Params.First(x =>
                        string.Equals(x.Name, field.Name, StringComparison.OrdinalIgnoreCase));
                    if (pending is not null && pendingType is not null &&
                        p.IsNumericSelfDelimited && IsNumericFqn(pendingType))
                    {
                        spc.ReportDiagnostic(Diagnostic.Create(
                            Rules.Adjacent,
                            model.Location,
                            model.TypeName,
                            pending,
                            pendingType,
                            field.Name,
                            p.InnerTypeFqn));
                    }

                    pending = field.Name;
                    pendingType = p.InnerTypeFqn;
                    break;
            }
        }
    }

    private static bool IsNumericFqn(string t) =>
        t is "int" or "long" or "double"
            or "global::System.Int32" or "global::System.Int64" or "global::System.Double"
            or "global::System.Numerics.BigInteger"
            or "global::McKeyLib.AocParse.Digits"
            or "global::McKeyLib.AocParse.Bits";

    private static void WarnPrefixConflicts(SourceProductionContext spc, string baseFqn, List<FmtModel> derived)
    {
        var leads = new List<(FmtModel Model, string Template, string Lead)>();
        foreach (var d in derived)
        {
            var err = FmtTemplate.TryParse(d.Template, out var items, out _, out _, d.Margin);
            if (err is not null || !FmtTemplate.IsAllLiteral(items))
                continue;
            var lead = FmtTemplate.TemplateLead(items);
            if (lead.Length == 0)
                continue;
            leads.Add((d, d.Template, lead));
        }

        for (var i = 0; i < leads.Count; i++)
        {
            for (var j = i + 1; j < leads.Count; j++)
            {
                var (mi, fi, li) = leads[i];
                var (mj, fj, lj) = leads[j];
                if (li.Length > 0 && lj.StartsWith(li, StringComparison.Ordinal))
                {
                    spc.ReportDiagnostic(Diagnostic.Create(
                        Rules.Prefix,
                        mi.Location,
                        baseFqn,
                        mi.TypeName,
                        fi,
                        mj.TypeName,
                        fj));
                }
            }
        }
    }

    private static string HintName(string fullName)
    {
        var sb = new StringBuilder("Fmt_");
        foreach (var ch in fullName)
            sb.Append(char.IsLetterOrDigit(ch) ? ch : '_');
        sb.Append(".g.cs");
        return sb.ToString();
    }

    internal sealed record ParamModel(
        string Name,
        string TypeFqn,
        string InnerTypeFqn,
        string? ElemFqn,
        bool IsNullable,
        CollKind Coll,
        bool IsSelfDelimited)
    {
        internal bool IsBoundedLeaf => Coll == CollKind.None && IsSelfDelimited;

        internal bool IsNumericSelfDelimited => Coll == CollKind.None && IsNumericFqn(InnerTypeFqn);

        internal static ParamModel From(IParameterSymbol p)
        {
            var type = p.Type;
            var isNullable = type.NullableAnnotation == NullableAnnotation.Annotated
                             || type is INamedTypeSymbol nn
                             && nn.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T;
            var inner = Unwrap(type);
            Classify(inner, out var coll, out var elem);
            var innerFqn = inner.ToDisplayString(TypeFmt);
            return new ParamModel(
                p.Name,
                type.ToDisplayString(TypeFmt),
                innerFqn,
                elem?.ToDisplayString(TypeFmt),
                isNullable,
                coll,
                coll == CollKind.None && (IsKnownSelfDelimited(innerFqn) || HasSelfDelimitedAttr(inner)));
        }

        private static bool HasSelfDelimitedAttr(ITypeSymbol t)
        {
            foreach (var attr in t.GetAttributes())
            {
                if (attr.AttributeClass?.ToDisplayString() == "McKeyLib.AocParse.SelfDelimitedAttribute")
                    return true;
            }

            return false;
        }

        private static bool IsKnownSelfDelimited(string t) =>
            t is "int" or "long" or "double" or "char"
                or "global::System.Int32" or "global::System.Int64" or "global::System.Double"
                or "global::System.Char"
                or "global::System.Numerics.BigInteger"
                or "global::McKeyLib.AocParse.Digits"
                or "global::McKeyLib.AocParse.Bits"
                or "global::McKeyLib.Geometry.Dir"
                or "global::McKeyLib.Geometry.Pos";

        private static ITypeSymbol Unwrap(ITypeSymbol t)
        {
            if (t is INamedTypeSymbol n && n.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T)
                return n.TypeArguments[0];
            return t.WithNullableAnnotation(NullableAnnotation.NotAnnotated);
        }

        private static void Classify(ITypeSymbol t, out CollKind coll, out ITypeSymbol? elem)
        {
            if (t is IArrayTypeSymbol arr)
            {
                coll = CollKind.Array;
                elem = arr.ElementType;
                return;
            }

            if (t is INamedTypeSymbol n && n.IsGenericType && n.TypeArguments.Length == 1)
            {
                var def = n.OriginalDefinition;
                var ns = def.ContainingNamespace?.ToDisplayString() ?? "";
                var name = def.Name;
                elem = n.TypeArguments[0];
                if (ns == "System.Collections.Generic" && name is "List" or "IList" or "IReadOnlyList")
                {
                    coll = CollKind.List;
                    return;
                }

                if (ns == "System.Collections.Generic" && name is "HashSet" or "ISet")
                {
                    coll = CollKind.HashSet;
                    return;
                }

                if (ns == "McKeyLib.AocParse")
                {
                    coll = name switch
                    {
                        "Lines" => CollKind.Lines,
                        "Blocks" => CollKind.Blocks,
                        "Sep" => CollKind.Sep,
                        _ => CollKind.None,
                    };
                    if (coll != CollKind.None)
                        return;
                }
            }

            coll = CollKind.None;
            elem = null;
        }

    }

    internal enum CollKind { None, List, HashSet, Array, Lines, Blocks, Sep }

    internal sealed record FmtModel(
        string FullName,
        string TypeName,
        string Template,
        bool Margin,
        ImmutableArray<ParamModel> Params,
        Location Location,
        string? BaseFullName,
        bool BaseIsAbstract,
        int MetadataToken);

    internal static class Rules
    {
        public static readonly DiagnosticDescriptor Unknown = new(
            UnknownField,
            "Unknown format field",
            "[Fmt] for {0} references unknown field(s): {1}. Available: {2}",
            "AocParse",
            DiagnosticSeverity.Error,
            true);

        public static readonly DiagnosticDescriptor Missing = new(
            MissingField,
            "Format must bind all fields",
            "[Fmt] for {0} must bind all fields; missing: {1}",
            "AocParse",
            DiagnosticSeverity.Error,
            true);

        public static readonly DiagnosticDescriptor Duplicate = new(
            DuplicateField,
            "Format binds a field more than once",
            "[Fmt] for {0} binds field(s) more than once: {1}",
            "AocParse",
            DiagnosticSeverity.Error,
            true);

        public static readonly DiagnosticDescriptor Template = new(
            TemplateError,
            "Invalid format template",
            "[Fmt] template error for {0}: {1}",
            "AocParse",
            DiagnosticSeverity.Error,
            true);

        public static readonly DiagnosticDescriptor Adjacent = new(
            AdjacentNumeric,
            "Adjacent numeric fields are greedy",
            "[Fmt] for {0}: field '{1}' ({2}) is adjacent to '{3}' ({4}); \"12\" is consumed by '{1}'. Put a literal between them ({{{1}}},{{{3}}})",
            "AocParse",
            DiagnosticSeverity.Warning,
            true);

        public static readonly DiagnosticDescriptor Collection = new(
            CollectionSpec,
            "Collection field needs an explicit separator spec",
            "[Fmt] for {0}: collection field '{1}' needs an explicit :spec (:hws, :line, :blocks, :glued, :comma, or a literal); the Layer 1 separator ladder is not used inside [Fmt]",
            "AocParse",
            DiagnosticSeverity.Error,
            true);

        public static readonly DiagnosticDescriptor Unbounded = new(
            UnboundedBoundary,
            "Unbounded field needs a literal boundary",
            "[Fmt] for {0}: unbounded field '{1}' {2}",
            "AocParse",
            DiagnosticSeverity.Error,
            true);

        public static readonly DiagnosticDescriptor NotCollection = new(
            NotACollection,
            "Separator spec on a non-collection field",
            "[Fmt] for {0}: field '{1}: {2}' uses :separator but is not List/HashSet/Array",
            "AocParse",
            DiagnosticSeverity.Error,
            true);

        public static readonly DiagnosticDescriptor Prefix = new(
            PrefixShadow,
            "Enum/sum case template is a prefix of a later case",
            "sum '{0}' — case '{1}' ([Fmt(\"{2}\")]) is a prefix of '{3}' ([Fmt(\"{4}\")]); '{3}' may be shadowed — put the longer case first",
            "AocParse",
            DiagnosticSeverity.Warning,
            true);
    }
}
