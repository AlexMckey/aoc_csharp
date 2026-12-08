namespace McKeyLib.Algo;

/// <summary>
/// Sparse Gauss–Jordan elimination over <see cref="Rational"/>.
/// <c>Solve</c> returns <c>null</c> when the equations contradict each other.
/// <see cref="Solution{V}.Fixed"/> is the unique value of one variable.
/// A determined value may be fractional; a variable that still depends on a free one is not fixed.
/// </summary>
public static class SparseGaussian
{
    public sealed class Equation<V> where V : notnull
    {
        private Equation(Dictionary<V, Rational> coefficients, Rational constant)
        {
            Coefficients = coefficients;
            Constant = constant;
        }

        public IReadOnlyDictionary<V, Rational> Coefficients { get; }

        public Rational Constant { get; }

        public static Equation<V> Of(int constant, params (V Variable, int Coefficient)[] terms)
        {
            var coefficients = new Dictionary<V, Rational>();
            foreach (var (variable, coefficient) in terms)
            {
                var next = Rational.FromInt(coefficient);
                if (coefficients.TryGetValue(variable, out var have))
                    next += have;
                if (next.IsZero)
                    coefficients.Remove(variable);
                else
                    coefficients[variable] = next;
            }

            return new Equation<V>(coefficients, Rational.FromInt(constant));
        }

        public Equation<V> Scale(Rational factor)
        {
            if (factor.IsZero)
                return new Equation<V>(new Dictionary<V, Rational>(), Rational.Zero);

            var scaled = new Dictionary<V, Rational>(Coefficients.Count);
            foreach (var (variable, coefficient) in Coefficients)
            {
                var next = coefficient * factor;
                if (!next.IsZero)
                    scaled[variable] = next;
            }

            return new Equation<V>(scaled, Constant * factor);
        }

        public Equation<V> Subtract(Equation<V> other)
        {
            var diff = new Dictionary<V, Rational>(Coefficients);
            foreach (var (variable, coefficient) in other.Coefficients)
            {
                var have = diff.TryGetValue(variable, out var existing) ? existing : Rational.Zero;
                var next = have - coefficient;
                if (next.IsZero)
                    diff.Remove(variable);
                else
                    diff[variable] = next;
            }

            return new Equation<V>(diff, Constant - other.Constant);
        }

        /// <summary>Remove <paramref name="variable"/> using a pivot whose coefficient of it is 1.</summary>
        public Equation<V> Eliminate(V variable, Equation<V> pivot) =>
            Coefficients.TryGetValue(variable, out var coefficient)
                ? Subtract(pivot.Scale(coefficient))
                : this;
    }

    /// <summary>Solved system. <see cref="Fixed"/> is set only for a variable determined uniquely.</summary>
    public sealed class Solution<V> where V : notnull
    {
        private readonly RowMap<V> _rows;

        internal Solution(RowMap<V> rows) => _rows = rows;

        public Rational? Fixed(V variable)
        {
            if (!_rows.TryGet(variable, out var equation))
                return null;
            return equation.Coefficients.Count == 1 && equation.Coefficients.ContainsKey(variable)
                ? equation.Constant
                : null;
        }
    }

    public static Solution<V>? Solve<V>(IEnumerable<Equation<V>> equations) where V : notnull
    {
        ArgumentNullException.ThrowIfNull(equations);
        var rows = new RowMap<V>();
        foreach (var equation in equations)
        {
            var next = Add(rows, equation);
            if (next is null)
                return null;
            rows = next;
        }

        return new Solution<V>(rows);
    }

    private static RowMap<V>? Add<V>(RowMap<V> rows, Equation<V> equation) where V : notnull
    {
        var reduced = equation;
        foreach (var (variable, row) in rows.Entries())
            reduced = reduced.Eliminate(variable, row);

        if (ChoosePivot(reduced, rows) is not { } chosen)
            return reduced.Constant.IsZero ? rows : null;

        var (pivotVariable, coefficient) = chosen;
        var pivot = reduced.Scale(Rational.One / coefficient);
        var cleared = new RowMap<V>();
        foreach (var (name, row) in rows.Entries())
            cleared.Set(name, row.Eliminate(pivotVariable, pivot));
        cleared.Set(pivotVariable, pivot);
        return cleared;
    }

    /// <summary>Fewest existing rows first, then the shortest coefficient, then the name.</summary>
    private static (V Variable, Rational Coefficient)? ChoosePivot<V>(Equation<V> equation, RowMap<V> rows)
        where V : notnull
    {
        (V Variable, Rational Coefficient)? best = null;
        foreach (var (variable, coefficient) in equation.Coefficients)
        {
            if (coefficient.IsZero)
                continue;
            if (best is null || Prefer(variable, coefficient, best.Value, rows))
                best = (variable, coefficient);
        }

        return best;
    }

    private static bool Prefer<V>(
        V variable,
        Rational coefficient,
        (V Variable, Rational Coefficient) current,
        RowMap<V> rows)
        where V : notnull
    {
        var byUse = rows.Uses(variable).CompareTo(rows.Uses(current.Variable));
        if (byUse != 0)
            return byUse < 0;

        var byWeight = coefficient.BitWeight.CompareTo(current.Coefficient.BitWeight);
        if (byWeight != 0)
            return byWeight < 0;

        return string.CompareOrdinal(variable.ToString(), current.Variable.ToString()) < 0;
    }

    internal sealed class RowMap<V> where V : notnull
    {
        private readonly List<V> _order = [];
        private readonly Dictionary<V, Equation<V>> _equations = new();

        public bool TryGet(V variable, out Equation<V> equation) =>
            _equations.TryGetValue(variable, out equation!);

        public void Set(V variable, Equation<V> equation)
        {
            if (_equations.ContainsKey(variable))
                _equations[variable] = equation;
            else
            {
                _order.Add(variable);
                _equations[variable] = equation;
            }
        }

        public IEnumerable<(V Variable, Equation<V> Equation)> Entries()
        {
            foreach (var variable in _order)
                yield return (variable, _equations[variable]);
        }

        public int Uses(V variable)
        {
            var count = 0;
            foreach (var equation in _equations.Values)
            {
                if (equation.Coefficients.ContainsKey(variable))
                    count++;
            }

            return count;
        }
    }
}
