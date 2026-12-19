using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Evaluation;

/// <summary>
/// SQLite's three-valued logic. A value is read as a boolean by casting it to NUMERIC: zero is false, NULL is unknown and
/// every other value is true, so <c>'english'</c> and <c>'0'</c> are false and <c>'1english'</c> is true
/// (<c>lang_expr.html</c> section 14). A boolean result is the INTEGER 1 or 0, or NULL.
/// </summary>
public static class SqlTruth
{
    private static readonly SqlValue True = SqlValue.FromInteger(1);
    private static readonly SqlValue False = SqlValue.FromInteger(0);

    /// <summary>Reads a value as a boolean, as a WHERE clause does.</summary>
    /// <param name="value">The value.</param>
    /// <returns>True, false, or <see langword="null"/> for NULL.</returns>
    public static bool? IsTrue(SqlValue value)
    {
        ArgumentNullException.ThrowIfNull(value);
        SqlValue number = SqlCast.ToNumeric(value);
        return number.StorageClass switch
        {
            SqlStorageClass.Null => null,
            SqlStorageClass.Integer => number.Integer != 0,
            _ => number.Real != 0,
        };
    }

    /// <summary>A boolean as SQLite gives it: 1, 0, or NULL for unknown.</summary>
    /// <param name="truth">The boolean.</param>
    /// <returns>The value.</returns>
    public static SqlValue ToValue(bool? truth) => truth switch
    {
        true => True,
        false => False,
        null => SqlValue.Null,
    };

    /// <summary>Three-valued NOT: NOT NULL is NULL.</summary>
    internal static bool? Not(bool? truth) => truth is bool known ? !known : null;
}
