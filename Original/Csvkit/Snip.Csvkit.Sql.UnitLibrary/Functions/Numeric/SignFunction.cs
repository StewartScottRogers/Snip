using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Numeric;

/// <summary>
/// <c>sign(X)</c> (<c>lang_corefunc.html</c>): the INTEGER -1, 0 or +1 as X is negative, zero or positive; NULL when X is
/// NULL or a string or blob that cannot be losslessly converted into a number. Observed, sqlite3 3.50.4: a TEXT is a
/// number only when it is well-formed (<c>sign(' 3 ')</c> is 1, <c>sign('12abc')</c> is NULL), and every BLOB is NULL
/// (<c>sign(x'33')</c>).
/// </summary>
internal sealed class SignFunction : IScalarFunction
{
    /// <inheritdoc/>
    public string Name => "sign";

    /// <inheritdoc/>
    public int ArgumentCount => 1;

    /// <inheritdoc/>
    public SqlValue Invoke(IReadOnlyList<SqlValue> arguments) =>
        SqlNumericArguments.TryReadNumber(arguments[0], out SqlValue? number)
            ? SqlValue.FromInteger(Math.Sign(SqlNumericArguments.AsDouble(number!)))
            : SqlValue.Null;

    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register() => SqlFunctionRegistry.BuiltIn.Add(new SignFunction());
}
