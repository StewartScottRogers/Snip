using Snip.Csvkit.Sql.Execution.Statements;
using Snip.Csvkit.Sql.Session;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sqlite.Connections;

/// <summary>
/// What a session would put in a database file at one moment, to tell whether it is still the same. It holds exactly what
/// the writer takes from a session: the <c>main</c> schema's tables, indexes, views and triggers in order, their SQL text, and every row's
/// rowid and values. Everything else in the file follows from those.
/// </summary>
/// <remarks>
/// The contents are compared, not the statements watched, so nothing depends on knowing which statements write: a change
/// is found however it was made, and what leaves the database as it was (a query, a rollback, a TEMP table, an UPDATE that
/// matches no row, an INSERT deleted again) is no change. The session never alters a stored row but replaces it, so holding
/// the rows' references holds their old values, and a row not replaced is known by its reference.
/// </remarks>
internal sealed class SessionContents
{
    private readonly (SqlSchemaObject Object, IReadOnlyList<SqlTableRow> Rows)[] objects;

    private SessionContents((SqlSchemaObject Object, IReadOnlyList<SqlTableRow> Rows)[] objects)
    {
        this.objects = objects;
    }

    /// <summary>The session's contents now.</summary>
    internal static SessionContents Of(SqlSession session) =>
        new([.. session.Catalogue.MainObjects.Select(schemaObject => (schemaObject, schemaObject is SqlSchemaTable table ? table.Rows : []))]);

    /// <summary>Whether a file written from either would hold the same.</summary>
    internal bool IsSameAs(SessionContents other) => AreSame(objects, other.objects, IsSameObject);

    private static bool IsSameObject((SqlSchemaObject Object, IReadOnlyList<SqlTableRow> Rows) left, (SqlSchemaObject Object, IReadOnlyList<SqlTableRow> Rows) right) =>
        (left.Object.Type, left.Object.Name, left.Object.TableName, left.Object.Sql) == (right.Object.Type, right.Object.Name, right.Object.TableName, right.Object.Sql)
        && AreSame(left.Rows, right.Rows, IsSameRow);

    private static bool IsSameRow(SqlTableRow left, SqlTableRow right) =>
        left.RowId == right.RowId && (ReferenceEquals(left.Values, right.Values) || AreSame(left.Values, right.Values, IsSameValue));

    // 5 and 5.0 are equal to SQL but not in a file. A REAL is compared by its bits, as 0.0 equals -0.0.
    private static bool IsSameValue(SqlValue left, SqlValue right) => left.StorageClass == right.StorageClass && left.StorageClass switch
    {
        SqlStorageClass.Null => true,
        SqlStorageClass.Integer => left.Integer == right.Integer,
        SqlStorageClass.Real => BitConverter.DoubleToInt64Bits(left.Real) == BitConverter.DoubleToInt64Bits(right.Real),
        SqlStorageClass.Text => string.Equals(left.Text, right.Text, StringComparison.Ordinal),
        _ => left.Blob.Span.SequenceEqual(right.Blob.Span),
    };

    private static bool AreSame<T>(IReadOnlyList<T> left, IReadOnlyList<T> right, Func<T, T, bool> isSame)
    {
        if (left.Count != right.Count)
        {
            return false;
        }

        for (int index = 0; index < left.Count; index++)
        {
            if (!isSame(left[index], right[index]))
            {
                return false;
            }
        }

        return true;
    }
}
