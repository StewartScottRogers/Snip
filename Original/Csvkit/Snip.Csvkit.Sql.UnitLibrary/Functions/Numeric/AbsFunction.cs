using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Numeric;

/// <summary>
/// <c>abs(X)</c> (<c>lang_corefunc.html</c>): the absolute value of X. An INTEGER stays INTEGER, NULL is NULL, and
/// <c>abs(-9223372036854775808)</c> is an <c>integer overflow</c> error. Any other value is a REAL: TEXT and BLOB by their
/// numeric prefix, so <c>abs('abc')</c> is <c>0.0</c> and <c>abs('-3')</c> is <c>3.0</c> (observed, sqlite3 3.50.4).
/// </summary>
internal sealed class AbsFunction : IScalarFunction
{
    /// <inheritdoc/>
    public string Name => "abs";

    /// <inheritdoc/>
    public int ArgumentCount => 1;

    /// <inheritdoc/>
    public SqlValue Invoke(IReadOnlyList<SqlValue> arguments)
    {
        SqlValue value = arguments[0];
        return value.StorageClass switch
        {
            SqlStorageClass.Null => SqlValue.Null,
            SqlStorageClass.Integer => AbsoluteInteger(value.Integer),
            _ => SqlValue.FromReal(Math.Abs(SqlNumericArguments.ToReal(value))),
        };
    }

    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register() => SqlFunctionRegistry.BuiltIn.Add(new AbsFunction());

    private static SqlValue AbsoluteInteger(long integer) =>
        integer == long.MinValue ? throw new SqlException("integer overflow") : SqlValue.FromInteger(Math.Abs(integer));
}
