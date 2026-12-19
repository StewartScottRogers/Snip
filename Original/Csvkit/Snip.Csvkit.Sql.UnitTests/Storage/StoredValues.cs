using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.UnitTests.Storage;

/// <summary>
/// Writes a value as the sqlite3 shell shows <c>typeof(x) || ':' || x</c>, such as <c>integer:12</c>, <c>real:12.0</c>
/// or <c>text: 12 </c>, so a test row reads as the shell's output; a BLOB is written <c>blob:X'0500'</c>.
/// </summary>
internal static class StoredValues
{
    internal static string Describe(SqlValue value) => value.StorageClass switch
    {
        SqlStorageClass.Null => "null",
        SqlStorageClass.Blob => "blob:X'" + Convert.ToHexString(value.Blob.Span) + "'",
        _ => value + ":" + SqlAffinityConversion.ToText(value).Text,
    };

    /// <summary>The value an SQL literal of the test rows stands for: <c>'text'</c>, <c>x'hex'</c>, NULL, or a number.</summary>
    internal static SqlValue Literal(string literal) => literal switch
    {
        "NULL" => SqlValue.Null,
        _ when literal.StartsWith('\'') => SqlValue.FromText(literal[1..^1]),
        _ when literal.StartsWith("x'", StringComparison.Ordinal) => SqlValue.FromBlob(Convert.FromHexString(literal[2..^1])),
        _ when long.TryParse(literal, System.Globalization.CultureInfo.InvariantCulture, out long integer) => SqlValue.FromInteger(integer),
        _ => SqlValue.FromReal(double.Parse(literal, System.Globalization.CultureInfo.InvariantCulture)),
    };
}
