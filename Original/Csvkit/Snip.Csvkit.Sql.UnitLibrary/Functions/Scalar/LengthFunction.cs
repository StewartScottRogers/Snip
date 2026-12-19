using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Scalar;

/// <summary>
/// <c>length(X)</c> (<c>lang_corefunc.html</c>): for a string, the number of characters prior to the first NUL character;
/// for a BLOB, the number of bytes; for a number, the length of its text (<c>length(-1.5)</c> is 4); NULL for NULL.
/// </summary>
internal sealed class LengthFunction : IScalarFunction
{
    /// <inheritdoc/>
    public string Name => "length";

    /// <inheritdoc/>
    public int ArgumentCount => 1;

    /// <inheritdoc/>
    public SqlValue Invoke(IReadOnlyList<SqlValue> arguments)
    {
        SqlValue value = arguments[0];
        return value.StorageClass switch
        {
            SqlStorageClass.Null => SqlValue.Null,
            SqlStorageClass.Blob => SqlValue.FromInteger(value.Blob.Length),
            _ => SqlValue.FromInteger(CharactersBeforeNul(SqlScalarArguments.ToText(value))),
        };
    }

    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register() => SqlFunctionRegistry.BuiltIn.Add(new LengthFunction());

    private static int CharactersBeforeNul(string text)
    {
        int nul = text.IndexOf('\0', StringComparison.Ordinal);
        return (nul < 0 ? text : text[..nul]).EnumerateRunes().Count();
    }
}
