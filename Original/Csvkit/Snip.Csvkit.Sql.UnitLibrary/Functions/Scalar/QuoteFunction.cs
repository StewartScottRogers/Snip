using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Scalar;

/// <summary>
/// <c>quote(X)</c> (<c>lang_corefunc.html</c>): the text of an SQL literal which is the value of its argument. Strings are
/// surrounded by single quotes with interior quotes doubled, and truncated before the first NUL; BLOBs are hexadecimal
/// literals (<c>X'00FF'</c>); NULL is <c>NULL</c>. A REAL is written so it reads back as the same number
/// (<see cref="SqlQuotedReal"/>).
/// </summary>
internal sealed class QuoteFunction : IScalarFunction
{
    /// <inheritdoc/>
    public string Name => "quote";

    /// <inheritdoc/>
    public int ArgumentCount => 1;

    /// <inheritdoc/>
    public SqlValue Invoke(IReadOnlyList<SqlValue> arguments)
    {
        SqlValue value = arguments[0];
        return SqlValue.FromText(value.StorageClass switch
        {
            SqlStorageClass.Null => "NULL",
            SqlStorageClass.Integer => value.Integer.ToString(CultureInfo.InvariantCulture),
            SqlStorageClass.Real => SqlQuotedReal.Format(value.Real),
            SqlStorageClass.Text => "'" + value.Text.Split('\0')[0].Replace("'", "''", StringComparison.Ordinal) + "'",
            _ => "X'" + Convert.ToHexString(value.Blob.Span) + "'",
        });
    }

    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register() => SqlFunctionRegistry.BuiltIn.Add(new QuoteFunction());
}
