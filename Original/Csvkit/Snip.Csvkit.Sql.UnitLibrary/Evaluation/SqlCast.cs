using System.Text;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Evaluation;

/// <summary>
/// <c>CAST(expr AS type-name)</c> (sqlite.org <c>lang_expr.html</c> section 13): unlike applying a column's affinity,
/// a CAST always converts, even when the conversion loses information. NULL stays NULL.
/// </summary>
public static class SqlCast
{
    /// <summary>
    /// The affinity a CAST converts to: a column's of that declared type (<c>datatype3.html</c> section 3.1), but
    /// NUMERIC for an empty type name, <c>CAST(x AS)</c> (observed, sqlite3 3.50.4: <c>typeof(CAST('1' AS))</c> is
    /// integer), where a column without a type has BLOB affinity.
    /// </summary>
    /// <param name="typeName">The type name as written, or empty.</param>
    /// <returns>The affinity.</returns>
    public static SqlAffinity AffinityOfTypeName(string typeName)
    {
        ArgumentNullException.ThrowIfNull(typeName);
        return typeName.Length == 0 ? SqlAffinity.Numeric : SqlTypeAffinity.OfDeclaredType(typeName);
    }

    /// <summary>Converts a value as a CAST to a type of <paramref name="affinity"/> does.</summary>
    /// <param name="value">The value.</param>
    /// <param name="affinity">The type name's affinity; BLOB (or none) converts to a BLOB.</param>
    /// <returns>The converted value, or NULL for NULL.</returns>
    public static SqlValue Apply(SqlValue value, SqlAffinity affinity)
    {
        ArgumentNullException.ThrowIfNull(value);
        return affinity switch
        {
            SqlAffinity.Text => ToText(value),
            SqlAffinity.Real => ToReal(value),
            SqlAffinity.Integer => ToInteger(value),
            SqlAffinity.Numeric => ToNumeric(value),
            _ => ToBlob(value),
        };
    }

    /// <summary>CAST AS TEXT: a number as SQLite prints it, a BLOB's bytes read as UTF-8.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The TEXT value, or NULL for NULL.</returns>
    public static SqlValue ToText(SqlValue value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return value.StorageClass == SqlStorageClass.Blob
            ? SqlValue.FromText(Encoding.UTF8.GetString(value.Blob.Span))
            : SqlAffinityConversion.ToText(value);
    }

    /// <summary>CAST AS BLOB: the value's text as UTF-8 bytes.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The BLOB value, or NULL for NULL.</returns>
    public static SqlValue ToBlob(SqlValue value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return value.StorageClass is SqlStorageClass.Null or SqlStorageClass.Blob
            ? value
            : SqlValue.FromBlob(Encoding.UTF8.GetBytes(ToText(value).Text));
    }

    /// <summary>
    /// CAST AS INTEGER: a REAL truncated toward zero, TEXT (or a BLOB's text) by its longest integer prefix; both
    /// clamped to 64 bits.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The INTEGER value, or NULL for NULL.</returns>
    public static SqlValue ToInteger(SqlValue value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return value.StorageClass switch
        {
            SqlStorageClass.Null or SqlStorageClass.Integer => value,
            SqlStorageClass.Real => SqlValue.FromInteger(SqlNumericPrefix.TruncateToInteger(value.Real)),
            _ => SqlValue.FromInteger(PrefixOf(value).ToInteger()),
        };
    }

    /// <summary>CAST AS REAL: TEXT (or a BLOB's text) by its longest real prefix, 0.0 when it has none.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The REAL value, or NULL for NULL.</returns>
    public static SqlValue ToReal(SqlValue value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return value.StorageClass switch
        {
            SqlStorageClass.Null or SqlStorageClass.Real => value,
            SqlStorageClass.Integer => SqlValue.FromReal(value.Integer),
            _ => SqlValue.FromReal(PrefixOf(value).ToReal()),
        };
    }

    /// <summary>
    /// CAST AS NUMERIC: an INTEGER or REAL stays as it is; TEXT (or a BLOB's text) becomes an INTEGER when it reads as a
    /// whole number that fits 64 bits, or as a whole REAL below 2^51, and a REAL otherwise.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The INTEGER or REAL value, or NULL for NULL.</returns>
    public static SqlValue ToNumeric(SqlValue value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return value.StorageClass is SqlStorageClass.Text or SqlStorageClass.Blob ? PrefixOf(value).ToNumeric() : value;
    }

    /// <summary>
    /// A value as arithmetic reads it (<c>lang_expr.html</c> section 2): an INTEGER or REAL as it is, TEXT (or a BLOB's
    /// text) by its numeric prefix with no whole-REAL narrowing (observed, sqlite3 3.50.4: <c>'1.0'+0</c> is 1.0).
    /// </summary>
    internal static SqlValue ToNumber(SqlValue value) =>
        value.StorageClass is SqlStorageClass.Text or SqlStorageClass.Blob ? PrefixOf(value).ToNumber() : value;

    private static SqlNumericPrefix PrefixOf(SqlValue value) => SqlNumericPrefix.Read(ToText(value).Text);
}
