using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Scalar;

/// <summary>
/// <c>replace(X,Y,Z)</c> (<c>lang_corefunc.html</c>): X with every instance of Y replaced by Z, compared with the BINARY
/// collation; X unchanged when Y is empty. Observed, sqlite3 3.50.4: NULL when any argument is NULL; numbers and BLOBs
/// are read as text and the result is always TEXT; matches do not overlap (<c>replace('aaa', 'aa', 'b')</c> is
/// <c>ba</c>).
/// </summary>
internal sealed class ReplaceFunction : IScalarFunction
{
    /// <inheritdoc/>
    public string Name => "replace";

    /// <inheritdoc/>
    public int ArgumentCount => 3;

    /// <inheritdoc/>
    public SqlValue Invoke(IReadOnlyList<SqlValue> arguments)
    {
        if (SqlScalarArguments.AnyNull(arguments))
        {
            return SqlValue.Null;
        }

        string text = SqlScalarArguments.ToText(arguments[0]);
        string pattern = SqlScalarArguments.ToText(arguments[1]);
        return SqlValue.FromText(pattern.Length == 0
            ? text
            : text.Replace(pattern, SqlScalarArguments.ToText(arguments[2]), StringComparison.Ordinal));
    }

    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register() => SqlFunctionRegistry.BuiltIn.Add(new ReplaceFunction());
}
