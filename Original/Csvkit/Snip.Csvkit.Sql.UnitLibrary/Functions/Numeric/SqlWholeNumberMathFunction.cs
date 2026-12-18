using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Numeric;

/// <summary>
/// <c>ceil</c>, <c>floor</c> or <c>trunc</c> (<c>lang_mathfunc.html</c>): an argument that is or reads as an INTEGER
/// is returned as that INTEGER (<c>ceil(5)</c> and <c>ceil('2')</c> are integers, observed, sqlite3 3.50.4); a REAL is
/// rounded to a whole REAL; anything else is NULL, as for every math function.
/// </summary>
/// <param name="name">The function's name.</param>
/// <param name="compute">The rounding on a floating point number.</param>
internal sealed class SqlWholeNumberMathFunction(string name, Func<double, double> compute) : IScalarFunction
{
    /// <inheritdoc/>
    public string Name => name;

    /// <inheritdoc/>
    public int ArgumentCount => 1;

    /// <inheritdoc/>
    public SqlValue Invoke(IReadOnlyList<SqlValue> arguments)
    {
        if (!SqlNumericArguments.TryReadNumber(arguments[0], out SqlValue? number))
        {
            return SqlValue.Null;
        }

        return number!.StorageClass == SqlStorageClass.Integer ? number : SqlValue.FromReal(compute(number.Real));
    }
}
