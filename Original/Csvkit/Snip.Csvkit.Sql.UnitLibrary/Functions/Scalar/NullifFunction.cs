using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Scalar;

/// <summary>
/// <c>nullif(X,Y)</c> (<c>lang_corefunc.html</c>): X if the arguments are different and NULL if they are the same,
/// compared with the BINARY collation and no type conversion. Observed, sqlite3 3.50.4: <c>nullif(1, 1.0)</c> is NULL,
/// <c>nullif(1, '1')</c> is 1 and <c>nullif('a', 'A')</c> is <c>a</c>.
/// </summary>
internal sealed class NullifFunction : IScalarFunction
{
    /// <inheritdoc/>
    public string Name => "nullif";

    /// <inheritdoc/>
    public int ArgumentCount => 2;

    /// <inheritdoc/>
    public SqlValue Invoke(IReadOnlyList<SqlValue> arguments) =>
        SqlValueComparer.Binary.Compare(arguments[0], arguments[1]) == 0 ? SqlValue.Null : arguments[0];

    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register() => SqlFunctionRegistry.BuiltIn.Add(new NullifFunction());
}
