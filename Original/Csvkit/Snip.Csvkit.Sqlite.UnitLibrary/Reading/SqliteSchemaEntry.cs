using Snip.Csvkit.Sql;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sqlite.Reading;

/// <summary>One row of <c>sqlite_schema</c> (<c>fileformat2.html</c> 2.6): a table, index, view or trigger.</summary>
/// <param name="Type"><c>table</c>, <c>index</c>, <c>view</c> or <c>trigger</c>.</param>
/// <param name="Name">The object's name.</param>
/// <param name="TableName">The table an index or trigger is on; a table's or view's own name.</param>
/// <param name="RootPage">The root page of a table's or index's b-tree; 0 for a view, trigger or virtual table.</param>
/// <param name="Sql">The CREATE statement; null for an index that a UNIQUE or PRIMARY KEY constraint makes.</param>
public sealed record SqliteSchemaEntry(string Type, string Name, string TableName, long RootPage, string? Sql)
{
    private const int ColumnCount = 5;

    private static readonly string[] ObjectTypes = ["table", "index", "view", "trigger"];

    /// <summary>Reads the row <c>(type, name, tbl_name, rootpage, sql)</c>.</summary>
    /// <exception cref="SqlException">A value is missing or of the wrong storage class, or the type is none of the four.</exception>
    internal static SqliteSchemaEntry FromRecord(SqlValue[] record)
    {
        if (record.Length < ColumnCount || TextOf(record[1]) is not string name)
        {
            throw SqliteErrors.Malformed();
        }

        return TextOf(record[0]) is string type && TextOf(record[2]) is string table && ObjectTypes.Contains(type)
            ? new SqliteSchemaEntry(type, name, table, RootPageOf(record[3], name), TextOf(record[4]))
            : throw SqliteErrors.MalformedSchema(name);
    }

    // Views and triggers hold 0 or NULL.
    private static long RootPageOf(SqlValue value, string name) => value.StorageClass switch
    {
        SqlStorageClass.Integer => value.Integer,
        SqlStorageClass.Null => 0,
        _ => throw SqliteErrors.MalformedSchema(name, " - invalid rootpage"),
    };

    private static string? TextOf(SqlValue value) => value.StorageClass == SqlStorageClass.Text ? value.Text : null;
}
