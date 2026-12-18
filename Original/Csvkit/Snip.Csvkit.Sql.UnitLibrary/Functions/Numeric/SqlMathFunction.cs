using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Numeric;

/// <summary>
/// A one-argument math function of <c>lang_mathfunc.html</c>, such as <c>sqrt(X)</c>: the argument is read by
/// <see cref="SqlNumericArguments.TryReadNumber"/>, NULL when it is not a number, and the result is a REAL, NULL for a
/// domain error (a NaN, as <c>sqrt(-1)</c>).
/// </summary>
/// <param name="name">The function's name.</param>
/// <param name="compute">The function on a floating point number.</param>
internal sealed class SqlMathFunction(string name, Func<double, double> compute) : IScalarFunction
{
    /// <inheritdoc/>
    public string Name => name;

    /// <inheritdoc/>
    public int ArgumentCount => 1;

    /// <inheritdoc/>
    public SqlValue Invoke(IReadOnlyList<SqlValue> arguments) =>
        SqlNumericArguments.TryReadNumber(arguments[0], out SqlValue? number)
            ? SqlValue.FromReal(compute(SqlNumericArguments.AsDouble(number!)))
            : SqlValue.Null;
}
