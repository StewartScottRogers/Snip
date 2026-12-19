using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Scalar;

/// <summary>
/// <c>zeroblob(N)</c> (<c>lang_corefunc.html</c>): a BLOB of N bytes of 0x00. Observed, sqlite3 3.50.4: N is read as an
/// integer (NULL and <c>'abc'</c> are 0, <c>2.9</c> is 2); a negative N is an empty BLOB; N above a billion is the error
/// <c>string or blob too big</c>.
/// </summary>
internal sealed class ZeroblobFunction : IScalarFunction
{
    /// <inheritdoc/>
    public string Name => "zeroblob";

    /// <inheritdoc/>
    public int ArgumentCount => 1;

    /// <inheritdoc/>
    public SqlValue Invoke(IReadOnlyList<SqlValue> arguments) =>
        SqlValue.FromBlob(new byte[SqlScalarArguments.RequireLength(SqlScalarArguments.ToInteger(arguments[0]))]);

    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register() => SqlFunctionRegistry.BuiltIn.Add(new ZeroblobFunction());
}
