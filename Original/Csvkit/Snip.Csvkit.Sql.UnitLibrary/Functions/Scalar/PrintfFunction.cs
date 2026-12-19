using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Functions.Scalar.Printf;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Scalar;

/// <summary>
/// <c>printf(FORMAT,...)</c> and its alias <c>format(FORMAT,...)</c> (<c>lang_corefunc.html</c>, <c>printf.html</c>): the
/// arguments formatted as SQLite's <c>sqlite3_mprintf()</c> does (<see cref="SqlPrintf"/>). Observed, sqlite3 3.50.4: NULL
/// with no arguments or a NULL format; a number as the format is read as its text.
/// </summary>
/// <param name="name"><c>printf</c> or <c>format</c>.</param>
internal sealed class PrintfFunction(string name) : IScalarFunction
{
    /// <inheritdoc/>
    public string Name => name;

    /// <inheritdoc/>
    public int ArgumentCount => SqlFunctionRegistry.AnyArgumentCount;

    /// <inheritdoc/>
    public SqlValue Invoke(IReadOnlyList<SqlValue> arguments) =>
        arguments.Count == 0 || arguments[0].IsNull
            ? SqlValue.Null
            : SqlPrintf.Format(SqlScalarArguments.ToText(arguments[0]), new SqlPrintfArguments(arguments, 1));

    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register()
    {
        SqlFunctionRegistry.BuiltIn.Add(new PrintfFunction("printf"));
        SqlFunctionRegistry.BuiltIn.Add(new PrintfFunction("format"));
    }
}
