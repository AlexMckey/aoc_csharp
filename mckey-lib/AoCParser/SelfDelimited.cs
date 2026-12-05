using System.Collections.Concurrent;
using System.Numerics;
using System.Reflection;
using McKeyLib.Geometry;

namespace McKeyLib.AocParse;

/// <summary>
/// Marker: <see cref="IParse{T}"/> for <typeparamref name="T"/> stops on its own,
/// without a following template literal.
/// </summary>
/// <remarks>
/// <c>[Fmt]</c> uses this to decide whether <c>{a}{b}</c> is legal. A registered
/// <see cref="IParse{T}"/> is not enough — <c>bool</c>, <see cref="Word"/>,
/// <see cref="Line"/>, <see cref="Rest"/>, grids, collections, and word-matching
/// enums need a boundary.
/// </remarks>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Enum)]
public sealed class SelfDelimitedAttribute : Attribute;

/// <summary>Runtime allowlist of self-delimited types, plus <see cref="SelfDelimitedAttribute"/>.</summary>
public static class SelfDelimited
{
    private static readonly ConcurrentDictionary<Type, byte> Known = new();

    static SelfDelimited()
    {
        Register<int>();
        Register<long>();
        Register<double>();
        Register<BigInteger>();
        Register<char>();
        Register<Digits>();
        Register<Bits>();
        Register<Dir>();
        Register<Pos>();
    }

    public static void Register<T>() => Known[typeof(T)] = 0;

    public static bool Is(Type type)
    {
        type = Unwrap(type);
        if (Known.ContainsKey(type))
            return true;
        return type.GetCustomAttribute<SelfDelimitedAttribute>() is not null;
    }

    public static bool IsNumeric(Type type)
    {
        type = Unwrap(type);
        return type == typeof(int)
               || type == typeof(long)
               || type == typeof(double)
               || type == typeof(BigInteger)
               || type == typeof(Digits)
               || type == typeof(Bits);
    }

    private static Type Unwrap(Type type) =>
        type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Nullable<>)
            ? type.GetGenericArguments()[0]
            : type;
}
