using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Text;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Scalar;

/// <summary>
/// <c>hex(X)</c> (<c>lang_corefunc.html</c>): the argument as a BLOB rendered as upper-case hexadecimal; a string or
/// number by the UTF-8 bytes of its text (<c>hex(12)</c> is <c>3132</c>). Observed, sqlite3 3.50.4: <c>hex(NULL)</c> is
/// the empty string.
/// </summary>
internal sealed class HexFunction : IScalarFunction
{
    /// <inheritdoc/>
    public string Name => "hex";

    /// <inheritdoc/>
    public int ArgumentCount => 1;

    /// <inheritdoc/>
    public SqlValue Invoke(IReadOnlyList<SqlValue> arguments)
    {
        SqlValue value = arguments[0];
        byte[] bytes = value.StorageClass switch
        {
            SqlStorageClass.Null => [],
            SqlStorageClass.Blob => value.Blob.ToArray(),
            _ => Encoding.UTF8.GetBytes(SqlScalarArguments.ToText(value)),
        };
        return SqlValue.FromText(Convert.ToHexString(bytes));
    }

    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register() => SqlFunctionRegistry.BuiltIn.Add(new HexFunction());
}
