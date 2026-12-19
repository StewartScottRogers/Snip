using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Scalar;

/// <summary>
/// <c>instr(X,Y)</c> (<c>lang_corefunc.html</c>): the character position of the first occurrence of Y within X, counted
/// from 1, or 0 when there is none; NULL when X or Y is NULL. When both are BLOBs the position counts bytes; otherwise
/// both are read as strings and it counts characters. Observed, sqlite3 3.50.4: an empty Y is found at 1.
/// </summary>
internal sealed class InstrFunction : IScalarFunction
{
    /// <inheritdoc/>
    public string Name => "instr";

    /// <inheritdoc/>
    public int ArgumentCount => 2;

    /// <inheritdoc/>
    public SqlValue Invoke(IReadOnlyList<SqlValue> arguments)
    {
        SqlValue haystack = arguments[0];
        SqlValue needle = arguments[1];
        if (haystack.IsNull || needle.IsNull)
        {
            return SqlValue.Null;
        }

        return SqlValue.FromInteger(haystack.StorageClass == SqlStorageClass.Blob && needle.StorageClass == SqlStorageClass.Blob
            ? haystack.Blob.Span.IndexOf(needle.Blob.Span) + 1
            : CharacterPosition(SqlScalarArguments.ToText(haystack), SqlScalarArguments.ToText(needle)));
    }

    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register() => SqlFunctionRegistry.BuiltIn.Add(new InstrFunction());

    private static int CharacterPosition(string haystack, string needle)
    {
        int index = haystack.IndexOf(needle, StringComparison.Ordinal);
        return index < 0 ? 0 : haystack[..index].EnumerateRunes().Count() + 1;
    }
}
