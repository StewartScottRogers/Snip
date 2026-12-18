using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Numeric;

/// <summary>
/// <c>round(X)</c> and <c>round(X,Y)</c> (<c>lang_corefunc.html</c>): a REAL, X rounded to Y digits to the right of the
/// decimal point, Y taken as 0 when omitted or negative. Observed, sqlite3 3.50.4: NULL when X or Y is NULL; even an
/// INTEGER X gives a REAL (<c>round(5)</c> is <c>5.0</c>); X is read as <c>abs()</c> reads it (<c>round('2.5x')</c> is
/// <c>3.0</c>) and Y by its integer prefix (<c>round(1.123456,'1e1')</c> is <c>1.1</c>, <c>round(1.123,2.9)</c> is
/// <c>1.12</c>). <see cref="SqlDecimalRounding"/> does the rounding.
/// </summary>
/// <param name="argumentCount">1 for <c>round(X)</c>, 2 for <c>round(X,Y)</c>.</param>
internal sealed class RoundFunction(int argumentCount) : IScalarFunction
{
    /// <inheritdoc/>
    public string Name => "round";

    /// <inheritdoc/>
    public int ArgumentCount => argumentCount;

    /// <inheritdoc/>
    public SqlValue Invoke(IReadOnlyList<SqlValue> arguments)
    {
        if (arguments.Any(argument => argument.IsNull))
        {
            return SqlValue.Null;
        }

        int decimalPlaces = arguments.Count == 2
            ? SqlDecimalRounding.HoldDecimalPlaces(SqlNumericArguments.ToInteger(arguments[1]))
            : 0;
        return SqlValue.FromReal(SqlDecimalRounding.Round(SqlNumericArguments.ToReal(arguments[0]), decimalPlaces));
    }

    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register()
    {
        SqlFunctionRegistry.BuiltIn.Add(new RoundFunction(1));
        SqlFunctionRegistry.BuiltIn.Add(new RoundFunction(2));
    }
}
