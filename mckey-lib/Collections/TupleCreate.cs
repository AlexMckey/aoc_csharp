using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace McKeyLib.Collections;

/// <summary>
/// Build a type from a value-tuple by matching a public constructor of the same arity.
/// <code>
/// var data = (leftList, rightList).Create&lt;Data&gt;();
/// var p = (3, 7).Create&lt;Point&gt;();
/// </code>
/// Argument types must be assignable to constructor parameters.
/// </summary>
public static class TupleCreateExtensions
{
    private static readonly ConcurrentDictionary<CacheKey, ConstructorInfo> Cache = new();

    private readonly record struct CacheKey(Type Target, int Arity, string ArgTypeKey);

    /// <summary>
    /// Create <typeparamref name="T"/> from tuple elements as constructor arguments
    /// (arity 1–8 via <see cref="ITuple"/>).
    /// </summary>
    public static T Create<T>(this ITuple tuple)
    {
        ArgumentNullException.ThrowIfNull(tuple);

        var n = tuple.Length;
        if (n is < 1 or > 8)
            throw new ArgumentException($"Tuple arity must be 1..8, got {n}.", nameof(tuple));

        var args = new object?[n];
        var argTypes = new Type[n];
        for (var i = 0; i < n; i++)
        {
            var v = tuple[i];
            args[i] = v;
            argTypes[i] = v?.GetType() ?? typeof(object);
        }

        var ctor = ResolveConstructor(typeof(T), argTypes, args);
        try
        {
            return (T)ctor.Invoke(args)!;
        }
        catch (TargetInvocationException ex) when (ex.InnerException is not null)
        {
            throw ex.InnerException;
        }
    }

    private static ConstructorInfo ResolveConstructor(Type target, Type[] argTypes, object?[] args)
    {
        var key = new CacheKey(target, argTypes.Length, string.Join("\u001f", argTypes.Select(t => t.AssemblyQualifiedName)));
        if (Cache.TryGetValue(key, out var cached))
            return cached;

        var arity = argTypes.Length;
        var candidates = target
            .GetConstructors(BindingFlags.Public | BindingFlags.Instance)
            .Where(c => c.GetParameters().Length == arity)
            .ToList();

        if (candidates.Count == 0)
            throw new InvalidOperationException(
                $"Type {target.Name} has no public constructor with {arity} parameter(s).");

        ConstructorInfo? best = null;
        var bestScore = int.MinValue;

        foreach (var ctor in candidates)
        {
            var ps = ctor.GetParameters();
            var score = 0;
            var ok = true;
            for (var i = 0; i < arity; i++)
            {
                var pt = ps[i].ParameterType;
                var at = argTypes[i];

                if (args[i] is null)
                {
                    if (pt.IsValueType && Nullable.GetUnderlyingType(pt) is null)
                    {
                        ok = false;
                        break;
                    }
                    score += 1;
                    continue;
                }

                if (pt == at)
                {
                    score += 3;
                    continue;
                }

                if (pt.IsAssignableFrom(at))
                {
                    score += 2;
                    continue;
                }

                var underlying = Nullable.GetUnderlyingType(pt);
                if (underlying is not null && underlying.IsAssignableFrom(at))
                {
                    score += 2;
                    continue;
                }

                ok = false;
                break;
            }

            if (ok && score > bestScore)
            {
                bestScore = score;
                best = ctor;
            }
        }

        if (best is null)
        {
            var want = string.Join(", ", argTypes.Select(t => t.Name));
            throw new InvalidOperationException(
                $"No public constructor on {target.Name} accepts ({want}).");
        }

        Cache[key] = best;
        return best;
    }
}
