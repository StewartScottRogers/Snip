using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Snip.Csvkit.Sql.Functions.Registry;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Functions.Scalar;

/// <summary>
/// <c>substr(X,Y,Z)</c>, <c>substr(X,Y)</c> and their alias <c>substring</c> (<c>lang_corefunc.html</c>): the substring of
/// X that begins with the Y-th character and is Z characters long, through the end when Z is omitted. The left-most
/// character is number 1; a negative Y counts from the right; a negative Z gives the abs(Z) characters before the Y-th.
/// A string is counted in characters, a BLOB in bytes (and the result is a BLOB); a number is read as its text. Y and Z
/// are read as integers. Observed, sqlite3 3.50.4: NULL when any argument is NULL, and for an empty BLOB; position 0 lies
/// just before the first character (<c>substr('hello', 0, 2)</c> is <c>h</c>); an omitted Z is a billion characters
/// (<c>substr('hello', -1000000004)</c> is <c>h</c>). <see cref="SqlSubstringRange"/> does the counting.
/// </summary>
/// <param name="name"><c>substr</c> or <c>substring</c>.</param>
/// <param name="argumentCount">2, or 3 with a length.</param>
internal sealed class SubstrFunction(string name, int argumentCount) : IScalarFunction
{
    /// <inheritdoc/>
    public string Name => name;

    /// <inheritdoc/>
    public int ArgumentCount => argumentCount;

    /// <inheritdoc/>
    public SqlValue Invoke(IReadOnlyList<SqlValue> arguments)
    {
        if (SqlScalarArguments.AnyNull(arguments))
        {
            return SqlValue.Null;
        }

        long start = SqlScalarArguments.ToInteger(arguments[1]);
        long? length = arguments.Count == 3 ? SqlScalarArguments.ToInteger(arguments[2]) : null;
        SqlValue value = arguments[0];
        return value.StorageClass == SqlStorageClass.Blob ? Bytes(value.Blob, start, length) : Characters(value, start, length);
    }

    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255", Justification = "ADR-0160: each function registers itself; no reflection, AOT-safe.")]
    internal static void Register()
    {
        SqlFunctionRegistry.BuiltIn.Add(new SubstrFunction("substr", 2));
        SqlFunctionRegistry.BuiltIn.Add(new SubstrFunction("substr", 3));
        SqlFunctionRegistry.BuiltIn.Add(new SubstrFunction("substring", 2));
        SqlFunctionRegistry.BuiltIn.Add(new SubstrFunction("substring", 3));
    }

    private static SqlValue Bytes(ReadOnlyMemory<byte> bytes, long start, long? length)
    {
        if (bytes.IsEmpty)
        {
            return SqlValue.Null;
        }

        Range range = SqlSubstringRange.Of(bytes.Length, start, length);
        return SqlValue.FromBlob(bytes.Span[range]);
    }

    private static SqlValue Characters(SqlValue value, long start, long? length)
    {
        System.Text.Rune[] characters = SqlScalarArguments.Characters(SqlScalarArguments.ToText(value));
        Range range = SqlSubstringRange.Of(characters.Length, start, length);
        return SqlValue.FromText(SqlScalarArguments.Join(characters[range]));
    }
}
