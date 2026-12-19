using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Numeric;

/// <summary>
/// A two-argument math function of <c>lang_mathfunc.html</c>, such as <c>pow(X,Y)</c>: NULL unless both arguments are
/// numbers (<see cref="SqlNumericArguments.TryReadNumber"/>), otherwise a REAL, NULL for a domain error (a NaN).
/// </summary>
/// <param name="name">The function's name.</param>
/// <param name="compute">The function on two floating point numbers, in argument order.</param>
internal sealed class SqlBinaryMathFunction(string name, Func<double, double, double> compute) : IScalarFunction
{
    /// <inheritdoc/>
    public string Name => name;

    /// <inheritdoc/>
    public int ArgumentCount => 2;

    /// <inheritdoc/>
    public SqlValue Invoke(IReadOnlyList<SqlValue> arguments)
    {
        if (!SqlNumericArguments.TryReadNumber(arguments[0], out SqlValue? left)
            || !SqlNumericArguments.TryReadNumber(arguments[1], out SqlValue? right))
        {
            return SqlValue.Null;
        }

        return SqlValue.FromReal(compute(SqlNumericArguments.AsDouble(left!), SqlNumericArguments.AsDouble(right!)));
    }
}
